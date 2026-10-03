namespace Movie.Domain.Users;

/// <summary>
/// A user's onboarding and taste preferences. Represents their questionnaire responses
/// across moods, worlds, themes, and decision factors, scoped one-to-one per account.
/// </summary>
public sealed class TastePreferences
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public int QuestionnaireVersion { get; set; } = 1;

    public TastePreferencesStatus Status { get; set; } = TastePreferencesStatus.NotStarted;

    public string[] Moods { get; set; } = [];

    public string[] Worlds { get; set; } = [];

    public string[] Themes { get; set; } = [];

    public string? DecisionFactor { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public int Revision { get; set; } = 1;
}
