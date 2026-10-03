using Microsoft.EntityFrameworkCore;

using Movie.Application.Abstractions.Account;
using Movie.Domain.Users;
using Movie.Infrastructure.Persistence;

namespace Movie.Infrastructure.Account;

public sealed class TastePreferencesStore(MovieDbContext context) : ITastePreferencesStore
{
    public async Task<TastePreferences?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await context.TastePreferences
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

    public async Task<TastePreferencesUpsertResult> UpsertAsync(
        TastePreferencesUpsertCommand command,
        CancellationToken cancellationToken = default)
    {
        var moods = command.Status == TastePreferencesStatus.Skipped ? [] : command.Moods;
        var worlds = command.Status == TastePreferencesStatus.Skipped ? [] : command.Worlds;
        var themes = command.Status == TastePreferencesStatus.Skipped ? [] : command.Themes;
        var decisionFactor = command.Status == TastePreferencesStatus.Skipped ? null : command.DecisionFactor;

        var existing = await context.TastePreferences
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.UserId == command.UserId, cancellationToken);

        if (existing is null)
        {
            if (command.Revision != 0)
            {
                return new TastePreferencesUpsertResult(
                    TastePreferencesUpsertOutcome.Conflict,
                    CurrentRevision: 0);
            }

            var now = DateTime.UtcNow;
            var newPreferences = new TastePreferences
            {
                UserId = command.UserId,
                QuestionnaireVersion = command.QuestionnaireVersion,
                Status = command.Status,
                Moods = moods,
                Worlds = worlds,
                Themes = themes,
                DecisionFactor = decisionFactor,
                CompletedAt = command.Status == TastePreferencesStatus.Completed ? now : null,
                CreatedAt = now,
                UpdatedAt = now,
                Revision = 1,
            };

            context.TastePreferences.Add(newPreferences);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return new TastePreferencesUpsertResult(
                    TastePreferencesUpsertOutcome.Success,
                    Preferences: newPreferences);
            }
            catch (DbUpdateException e) when (UniqueViolations.Caused(e))
            {
                context.ForgetPendingInserts<TastePreferences>();

                existing = await context.TastePreferences
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.UserId == command.UserId, cancellationToken);

                if (existing is not null && IsIdentical(existing, command.QuestionnaireVersion, command.Status, moods, worlds, themes, decisionFactor))
                {
                    return new TastePreferencesUpsertResult(
                        TastePreferencesUpsertOutcome.Success,
                        Preferences: existing);
                }

                return new TastePreferencesUpsertResult(
                    TastePreferencesUpsertOutcome.Conflict,
                    CurrentRevision: existing?.Revision ?? 1);
            }
        }

        // Idempotent retry: if payload is identical and revision matches current or prior revision, succeed safely.
        if (IsIdentical(existing, command.QuestionnaireVersion, command.Status, moods, worlds, themes, decisionFactor)
            && (command.Revision == existing.Revision || command.Revision == existing.Revision - 1))
        {
            return new TastePreferencesUpsertResult(
                TastePreferencesUpsertOutcome.Success,
                Preferences: existing);
        }

        if (command.Revision != existing.Revision)
        {
            return new TastePreferencesUpsertResult(
                TastePreferencesUpsertOutcome.Conflict,
                CurrentRevision: existing.Revision);
        }

        existing.QuestionnaireVersion = command.QuestionnaireVersion;
        existing.Status = command.Status;
        existing.Moods = moods;
        existing.Worlds = worlds;
        existing.Themes = themes;
        existing.DecisionFactor = decisionFactor;
        existing.Revision += 1;
        existing.UpdatedAt = DateTime.UtcNow;

        if (command.Status == TastePreferencesStatus.Completed)
        {
            existing.CompletedAt ??= DateTime.UtcNow;
        }
        else
        {
            existing.CompletedAt = null;
        }

        await context.SaveChangesAsync(cancellationToken);

        return new TastePreferencesUpsertResult(
            TastePreferencesUpsertOutcome.Success,
            Preferences: existing);
    }

    private static bool IsIdentical(
        TastePreferences existing,
        int questionnaireVersion,
        TastePreferencesStatus status,
        string[] moods,
        string[] worlds,
        string[] themes,
        string? decisionFactor)
    {
        return existing.QuestionnaireVersion == questionnaireVersion
            && existing.Status == status
            && string.Equals(existing.DecisionFactor, decisionFactor, StringComparison.Ordinal)
            && existing.Moods.SequenceEqual(moods)
            && existing.Worlds.SequenceEqual(worlds)
            && existing.Themes.SequenceEqual(themes);
    }
}
