using Movie.Domain.Users;

namespace Movie.Application.Features.Account;

public sealed record TastePreferencesDto(
    Guid UserId,
    int QuestionnaireVersion,
    TastePreferencesStatus Status,
    string[] Moods,
    string[] Worlds,
    string[] Themes,
    string? DecisionFactor,
    DateTime? CompletedAt,
    DateTime? UpdatedAt,
    int Revision)
{
    public static TastePreferencesDto Default(Guid userId) => new(
        userId,
        TastePreferencesCatalog.SupportedQuestionnaireVersion,
        TastePreferencesStatus.NotStarted,
        [],
        [],
        [],
        null,
        null,
        null,
        0);

    public static TastePreferencesDto From(TastePreferences entity) => new(
        entity.UserId,
        entity.QuestionnaireVersion,
        entity.Status,
        entity.Moods,
        entity.Worlds,
        entity.Themes,
        entity.DecisionFactor,
        entity.CompletedAt,
        entity.UpdatedAt,
        entity.Revision);
}
