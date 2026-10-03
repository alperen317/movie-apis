using Movie.Domain.Users;

namespace Movie.Application.Abstractions.Account;

public sealed record TastePreferencesUpsertCommand(
    Guid UserId,
    int QuestionnaireVersion,
    TastePreferencesStatus Status,
    string[] Moods,
    string[] Worlds,
    string[] Themes,
    string? DecisionFactor,
    int Revision);

public enum TastePreferencesUpsertOutcome
{
    Success,
    Conflict,
}

public sealed record TastePreferencesUpsertResult(
    TastePreferencesUpsertOutcome Outcome,
    TastePreferences? Preferences = null,
    int? CurrentRevision = null);

public interface ITastePreferencesStore
{
    Task<TastePreferences?> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<TastePreferencesUpsertResult> UpsertAsync(
        TastePreferencesUpsertCommand command,
        CancellationToken cancellationToken = default);
}
