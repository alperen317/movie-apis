using Movie.Api.Endpoints;
using Movie.Domain.Users;

using Shouldly;

namespace Movie.Application.Tests;

public sealed class TastePreferencesValidationTests
{
    [Fact]
    public void Valid_completed_request_passes_validation()
    {
        var request = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "completed",
            Moods: ["laugh", "chill"],
            Worlds: ["scifi", "fantasy"],
            Themes: ["cyberpunk", "plotTwist", "timeLoop"],
            DecisionFactor: "surprise",
            Revision: 0);

        var result = request.Validate(out var status);

        result.ShouldBeNull();
        status.ShouldBe(TastePreferencesStatus.Completed);
    }

    [Fact]
    public void Unsupported_questionnaire_version_is_rejected()
    {
        var request = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 2,
            Status: "completed",
            Moods: ["laugh"],
            Worlds: ["scifi"],
            Themes: ["cyberpunk"],
            DecisionFactor: "surprise",
            Revision: 0);

        var result = request.Validate(out _);

        result.ShouldNotBeNull();
    }

    [Theory]
    [InlineData("not_started")]
    [InlineData("NOT_STARTED")]
    public void Not_started_status_cannot_be_set_directly(string statusStr)
    {
        var request = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: statusStr,
            Moods: [],
            Worlds: [],
            Themes: [],
            DecisionFactor: null,
            Revision: 0);

        var result = request.Validate(out _);

        result.ShouldNotBeNull();
    }

    [Fact]
    public void Unknown_status_is_rejected()
    {
        var request = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "in_progress",
            Moods: [],
            Worlds: [],
            Themes: [],
            DecisionFactor: null,
            Revision: 0);

        var result = request.Validate(out _);

        result.ShouldNotBeNull();
    }

    [Fact]
    public void Draft_allows_partial_or_empty_responses()
    {
        var request = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: ["laugh"],
            Worlds: [],
            Themes: [],
            DecisionFactor: null,
            Revision: 0);

        var result = request.Validate(out var status);

        result.ShouldBeNull();
        status.ShouldBe(TastePreferencesStatus.Draft);
    }

    [Fact]
    public void Completed_requires_at_least_one_selection_for_all_categories_and_decision_factor()
    {
        var missingMoods = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "completed",
            Moods: [],
            Worlds: ["scifi"],
            Themes: ["cyberpunk"],
            DecisionFactor: "surprise",
            Revision: 0);

        missingMoods.Validate(out _).ShouldNotBeNull();

        var missingDecision = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "completed",
            Moods: ["laugh"],
            Worlds: ["scifi"],
            Themes: ["cyberpunk"],
            DecisionFactor: null,
            Revision: 0);

        missingDecision.Validate(out _).ShouldNotBeNull();
    }

    [Fact]
    public void Exceeding_max_selection_limits_is_rejected()
    {
        var tooManyMoods = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: ["laugh", "chill", "deep"], // max 2
            Worlds: ["scifi"],
            Themes: ["cyberpunk"],
            DecisionFactor: null,
            Revision: 0);

        tooManyMoods.Validate(out _).ShouldNotBeNull();

        var tooManyThemes = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: ["laugh"],
            Worlds: ["scifi"],
            Themes: ["cyberpunk", "timeLoop", "revenge", "dystopia"], // max 3
            DecisionFactor: null,
            Revision: 0);

        tooManyThemes.Validate(out _).ShouldNotBeNull();
    }

    [Fact]
    public void Duplicate_selections_are_rejected()
    {
        var duplicateMoods = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: ["laugh", "laugh"],
            Worlds: [],
            Themes: [],
            DecisionFactor: null,
            Revision: 0);

        duplicateMoods.Validate(out _).ShouldNotBeNull();
    }

    [Fact]
    public void Unknown_ids_are_rejected()
    {
        var unknownMood = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: ["non_existent_mood"],
            Worlds: [],
            Themes: [],
            DecisionFactor: null,
            Revision: 0);

        unknownMood.Validate(out _).ShouldNotBeNull();

        var unknownDecision = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: [],
            Worlds: [],
            Themes: [],
            DecisionFactor: "non_existent_factor",
            Revision: 0);

        unknownDecision.Validate(out _).ShouldNotBeNull();
    }

    [Fact]
    public void Negative_revision_is_rejected()
    {
        var negativeRevision = new UpdateTastePreferencesRequest(
            QuestionnaireVersion: 1,
            Status: "draft",
            Moods: [],
            Worlds: [],
            Themes: [],
            DecisionFactor: null,
            Revision: -1);

        negativeRevision.Validate(out _).ShouldNotBeNull();
    }
}
