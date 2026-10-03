namespace Movie.Domain.Users;

public static class TastePreferencesCatalog
{
    public const int SupportedQuestionnaireVersion = 1;

    public const int MaxMoods = 2;
    public const int MaxWorlds = 2;
    public const int MaxThemes = 3;

    public static readonly IReadOnlySet<string> ValidMoods = new HashSet<string>(StringComparer.Ordinal)
    {
        "laugh",
        "deep",
        "adrenaline",
        "mind",
        "chill",
        "wonder",
    };

    public static readonly IReadOnlySet<string> ValidWorlds = new HashSet<string>(StringComparer.Ordinal)
    {
        "realLife",
        "scifi",
        "crime",
        "fantasy",
        "human",
        "tactical",
        "animation",
    };

    public static readonly IReadOnlySet<string> ValidThemes = new HashSet<string>(StringComparer.Ordinal)
    {
        "plotTwist",
        "cyberpunk",
        "coldWar",
        "serialKiller",
        "timeLoop",
        "revenge",
        "deepSpace",
        "supernatural",
        "dystopia",
        "mob",
        "darkComedy",
        "familySecrets",
        "survival",
        "mythology",
        "comingOfAge",
        "forbiddenLove",
        "aiEthics",
        "warHistory",
        "mindGames",
        "natureVsMan",
    };

    public static readonly IReadOnlySet<string> ValidDecisionFactors = new HashSet<string>(StringComparer.Ordinal)
    {
        "ratings",
        "creators",
        "friends",
        "awards",
        "visuals",
        "trends",
        "surprise",
    };
}
