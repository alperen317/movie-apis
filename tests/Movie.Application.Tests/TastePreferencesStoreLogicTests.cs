using Movie.Application.Abstractions.Account;
using Movie.Domain.Users;
using Movie.Infrastructure.Account;
using Movie.Infrastructure.Persistence;

using Shouldly;

namespace Movie.Application.Tests;

public sealed class TastePreferencesStoreLogicTests
{
    private sealed class InMemoryFakeTastePreferencesStore : ITastePreferencesStore
    {
        private readonly Dictionary<Guid, TastePreferences> _data = new();
        private readonly object _lock = new();

        public Task<TastePreferences?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                _data.TryGetValue(userId, out var item);
                return Task.FromResult(item is null ? null : Clone(item));
            }
        }

        public Task<TastePreferencesUpsertResult> UpsertAsync(TastePreferencesUpsertCommand command, CancellationToken cancellationToken = default)
        {
            lock (_lock)
            {
                var moods = command.Status == TastePreferencesStatus.Skipped ? [] : command.Moods;
                var worlds = command.Status == TastePreferencesStatus.Skipped ? [] : command.Worlds;
                var themes = command.Status == TastePreferencesStatus.Skipped ? [] : command.Themes;
                var decisionFactor = command.Status == TastePreferencesStatus.Skipped ? null : command.DecisionFactor;

                if (!_data.TryGetValue(command.UserId, out var existing))
                {
                    if (command.Revision != 0)
                    {
                        return Task.FromResult(new TastePreferencesUpsertResult(
                            TastePreferencesUpsertOutcome.Conflict,
                            CurrentRevision: 0));
                    }

                    var now = DateTime.UtcNow;
                    var created = new TastePreferences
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

                    _data[command.UserId] = created;
                    return Task.FromResult(new TastePreferencesUpsertResult(
                        TastePreferencesUpsertOutcome.Success,
                        Preferences: Clone(created)));
                }

                // Idempotent retry check
                if (IsIdentical(existing, command.QuestionnaireVersion, command.Status, moods, worlds, themes, decisionFactor)
                    && (command.Revision == existing.Revision || command.Revision == existing.Revision - 1))
                {
                    return Task.FromResult(new TastePreferencesUpsertResult(
                        TastePreferencesUpsertOutcome.Success,
                        Preferences: Clone(existing)));
                }

                if (command.Revision != existing.Revision)
                {
                    return Task.FromResult(new TastePreferencesUpsertResult(
                        TastePreferencesUpsertOutcome.Conflict,
                        CurrentRevision: existing.Revision));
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

                return Task.FromResult(new TastePreferencesUpsertResult(
                    TastePreferencesUpsertOutcome.Success,
                    Preferences: Clone(existing)));
            }
        }

        private static bool IsIdentical(TastePreferences existing, int questionnaireVersion, TastePreferencesStatus status, string[] moods, string[] worlds, string[] themes, string? decisionFactor)
        {
            return existing.QuestionnaireVersion == questionnaireVersion
                && existing.Status == status
                && string.Equals(existing.DecisionFactor, decisionFactor, StringComparison.Ordinal)
                && existing.Moods.SequenceEqual(moods)
                && existing.Worlds.SequenceEqual(worlds)
                && existing.Themes.SequenceEqual(themes);
        }

        private static TastePreferences Clone(TastePreferences source) => new()
        {
            Id = source.Id,
            UserId = source.UserId,
            QuestionnaireVersion = source.QuestionnaireVersion,
            Status = source.Status,
            Moods = (string[])source.Moods.Clone(),
            Worlds = (string[])source.Worlds.Clone(),
            Themes = (string[])source.Themes.Clone(),
            DecisionFactor = source.DecisionFactor,
            CompletedAt = source.CompletedAt,
            CreatedAt = source.CreatedAt,
            UpdatedAt = source.UpdatedAt,
            Revision = source.Revision,
        };
    }

    [Fact]
    public async Task Create_draft_succeeds_with_revision_1_and_null_completed_at()
    {
        var store = new InMemoryFakeTastePreferencesStore();
        var userId = Guid.NewGuid();

        var result = await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId,
            QuestionnaireVersion: 1,
            Status: TastePreferencesStatus.Draft,
            Moods: ["laugh"],
            Worlds: ["scifi"],
            Themes: [],
            DecisionFactor: null,
            Revision: 0));

        result.Outcome.ShouldBe(TastePreferencesUpsertOutcome.Success);
        result.Preferences.ShouldNotBeNull();
        result.Preferences.Revision.ShouldBe(1);
        result.Preferences.Status.ShouldBe(TastePreferencesStatus.Draft);
        result.Preferences.CompletedAt.ShouldBeNull();
    }

    [Fact]
    public async Task Transition_to_completed_increments_revision_and_sets_completed_at()
    {
        var store = new InMemoryFakeTastePreferencesStore();
        var userId = Guid.NewGuid();

        // Step 1: Draft
        await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId, 1, TastePreferencesStatus.Draft, ["laugh"], [], [], null, 0));

        // Step 2: Completed
        var completedResult = await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId,
            1,
            TastePreferencesStatus.Completed,
            ["laugh", "chill"],
            ["scifi"],
            ["cyberpunk"],
            "surprise",
            1));

        completedResult.Outcome.ShouldBe(TastePreferencesUpsertOutcome.Success);
        completedResult.Preferences.ShouldNotBeNull();
        completedResult.Preferences.Revision.ShouldBe(2);
        completedResult.Preferences.Status.ShouldBe(TastePreferencesStatus.Completed);
        completedResult.Preferences.CompletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Transition_to_skipped_clears_selections_and_sets_completed_at_null()
    {
        var store = new InMemoryFakeTastePreferencesStore();
        var userId = Guid.NewGuid();

        // Step 1: Completed
        await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId, 1, TastePreferencesStatus.Completed, ["laugh"], ["scifi"], ["cyberpunk"], "surprise", 0));

        // Step 2: Skipped (even if client provided non-empty arrays)
        var skippedResult = await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId,
            1,
            TastePreferencesStatus.Skipped,
            ["laugh"],
            ["scifi"],
            ["cyberpunk"],
            "surprise",
            1));

        skippedResult.Outcome.ShouldBe(TastePreferencesUpsertOutcome.Success);
        skippedResult.Preferences.ShouldNotBeNull();
        skippedResult.Preferences.Revision.ShouldBe(2);
        skippedResult.Preferences.Status.ShouldBe(TastePreferencesStatus.Skipped);
        skippedResult.Preferences.Moods.ShouldBeEmpty();
        skippedResult.Preferences.Worlds.ShouldBeEmpty();
        skippedResult.Preferences.Themes.ShouldBeEmpty();
        skippedResult.Preferences.DecisionFactor.ShouldBeNull();
        skippedResult.Preferences.CompletedAt.ShouldBeNull();
    }

    [Fact]
    public async Task Stale_revision_returns_conflict_with_current_revision()
    {
        var store = new InMemoryFakeTastePreferencesStore();
        var userId = Guid.NewGuid();

        // Revision becomes 1
        await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId, 1, TastePreferencesStatus.Draft, ["laugh"], [], [], null, 0));

        // Attempt update with revision 0
        var staleResult = await store.UpsertAsync(new TastePreferencesUpsertCommand(
            userId, 1, TastePreferencesStatus.Draft, ["chill"], [], [], null, 0));

        staleResult.Outcome.ShouldBe(TastePreferencesUpsertOutcome.Conflict);
        staleResult.CurrentRevision.ShouldBe(1);
    }

    [Fact]
    public async Task Safe_idempotent_retry_returns_success_without_incrementing_revision()
    {
        var store = new InMemoryFakeTastePreferencesStore();
        var userId = Guid.NewGuid();

        var command = new TastePreferencesUpsertCommand(
            userId, 1, TastePreferencesStatus.Completed, ["laugh"], ["scifi"], ["cyberpunk"], "surprise", 0);

        var first = await store.UpsertAsync(command);
        first.Outcome.ShouldBe(TastePreferencesUpsertOutcome.Success);
        first.Preferences!.Revision.ShouldBe(1);

        // Immediate retry with exact same payload and original revision 0
        var retry = await store.UpsertAsync(command);
        retry.Outcome.ShouldBe(TastePreferencesUpsertOutcome.Success);
        retry.Preferences!.Revision.ShouldBe(1);
    }
}
