using Movie.Application.Features.Account;
using Movie.Domain.Users;

namespace Movie.Api.Endpoints;

public sealed record UpdateTastePreferencesRequest(
    int QuestionnaireVersion,
    string? Status,
    string[]? Moods,
    string[]? Worlds,
    string[]? Themes,
    string? DecisionFactor,
    int Revision)
{
    public IResult? Validate(out TastePreferencesStatus parsedStatus)
    {
        parsedStatus = default;
        var errors = new Dictionary<string, string[]>();

        if (QuestionnaireVersion != TastePreferencesCatalog.SupportedQuestionnaireVersion)
        {
            errors["questionnaireVersion"] = [$"Questionnaire version {QuestionnaireVersion} is not supported. Version 1 is required."];
        }

        if (Revision < 0)
        {
            errors["revision"] = ["Revision must be a non-negative integer."];
        }

        if (string.IsNullOrWhiteSpace(Status))
        {
            errors["status"] = ["Status is required."];
        }
        else if (Status.Equals("not_started", StringComparison.OrdinalIgnoreCase))
        {
            errors["status"] = ["Status 'not_started' cannot be set directly. Valid statuses to write are 'draft', 'completed', or 'skipped'."];
        }
        else if (Status.Equals("draft", StringComparison.OrdinalIgnoreCase))
        {
            parsedStatus = TastePreferencesStatus.Draft;
        }
        else if (Status.Equals("completed", StringComparison.OrdinalIgnoreCase))
        {
            parsedStatus = TastePreferencesStatus.Completed;
        }
        else if (Status.Equals("skipped", StringComparison.OrdinalIgnoreCase))
        {
            parsedStatus = TastePreferencesStatus.Skipped;
        }
        else
        {
            errors["status"] = ["Status must be one of 'draft', 'completed', or 'skipped'."];
        }

        var moods = Moods ?? [];
        if (moods.Distinct(StringComparer.Ordinal).Count() != moods.Length)
        {
            errors["moods"] = ["Moods cannot contain duplicate selections."];
        }
        else if (moods.Any(m => !TastePreferencesCatalog.ValidMoods.Contains(m)))
        {
            errors["moods"] = ["Moods contains one or more invalid selections."];
        }
        else if (moods.Length > TastePreferencesCatalog.MaxMoods)
        {
            errors["moods"] = [$"At most {TastePreferencesCatalog.MaxMoods} moods can be selected."];
        }

        var worlds = Worlds ?? [];
        if (worlds.Distinct(StringComparer.Ordinal).Count() != worlds.Length)
        {
            errors["worlds"] = ["Worlds cannot contain duplicate selections."];
        }
        else if (worlds.Any(w => !TastePreferencesCatalog.ValidWorlds.Contains(w)))
        {
            errors["worlds"] = ["Worlds contains one or more invalid selections."];
        }
        else if (worlds.Length > TastePreferencesCatalog.MaxWorlds)
        {
            errors["worlds"] = [$"At most {TastePreferencesCatalog.MaxWorlds} worlds can be selected."];
        }

        var themes = Themes ?? [];
        if (themes.Distinct(StringComparer.Ordinal).Count() != themes.Length)
        {
            errors["themes"] = ["Themes cannot contain duplicate selections."];
        }
        else if (themes.Any(t => !TastePreferencesCatalog.ValidThemes.Contains(t)))
        {
            errors["themes"] = ["Themes contains one or more invalid selections."];
        }
        else if (themes.Length > TastePreferencesCatalog.MaxThemes)
        {
            errors["themes"] = [$"At most {TastePreferencesCatalog.MaxThemes} themes can be selected."];
        }

        if (!string.IsNullOrWhiteSpace(DecisionFactor))
        {
            if (!TastePreferencesCatalog.ValidDecisionFactors.Contains(DecisionFactor))
            {
                errors["decisionFactor"] = ["Decision factor contains an invalid selection."];
            }
        }

        // Requirements specific to completed status
        if (parsedStatus == TastePreferencesStatus.Completed)
        {
            if (moods.Length < 1 && !errors.ContainsKey("moods"))
            {
                errors["moods"] = ["At least 1 mood is required when completing preferences."];
            }

            if (worlds.Length < 1 && !errors.ContainsKey("worlds"))
            {
                errors["worlds"] = ["At least 1 world is required when completing preferences."];
            }

            if (themes.Length < 1 && !errors.ContainsKey("themes"))
            {
                errors["themes"] = ["At least 1 theme is required when completing preferences."];
            }

            if (string.IsNullOrWhiteSpace(DecisionFactor) && !errors.ContainsKey("decisionFactor"))
            {
                errors["decisionFactor"] = ["A valid decision factor is required when completing preferences."];
            }
        }

        return errors.Count == 0 ? null : Results.ValidationProblem(errors);
    }

    public UpsertTastePreferencesCommand ToCommand(Guid userId, TastePreferencesStatus parsedStatus) => new(
        userId,
        QuestionnaireVersion,
        parsedStatus,
        Moods ?? [],
        Worlds ?? [],
        Themes ?? [],
        string.IsNullOrWhiteSpace(DecisionFactor) ? null : DecisionFactor,
        Revision);
}
