using System.Net;
using System.Net.Http.Json;

using Microsoft.EntityFrameworkCore;

using Movie.Application.Features.Account;
using Movie.Domain.Users;

using Shouldly;

namespace Movie.Api.IntegrationTests;

public sealed class TastePreferencesTests(MovieApiFactory factory) : IClassFixture<MovieApiFactory>
{
    [Fact]
    public async Task Get_unregistered_user_returns_default_not_started()
    {
        var (client, _) = await SignedInAsync();

        var response = await client.GetAsync("/me/taste-preferences");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var preferences = await response.Content.ReadFromJsonAsync<TastePreferencesDto>();

        preferences.ShouldNotBeNull();
        preferences.Status.ShouldBe(TastePreferencesStatus.NotStarted);
        preferences.QuestionnaireVersion.ShouldBe(1);
        preferences.Moods.ShouldBeEmpty();
        preferences.Worlds.ShouldBeEmpty();
        preferences.Themes.ShouldBeEmpty();
        preferences.DecisionFactor.ShouldBeNull();
        preferences.CompletedAt.ShouldBeNull();
        preferences.UpdatedAt.ShouldBeNull();
        preferences.Revision.ShouldBe(0);
    }

    [Fact]
    public async Task Put_draft_persists_and_transition_to_completed_sets_completed_at()
    {
        var (client, _) = await SignedInAsync();

        // 1. Save draft with revision 0
        var draftResponse = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new[] { "laugh" },
            worlds = new[] { "scifi" },
            themes = new[] { "cyberpunk" },
            decisionFactor = (string?)null,
            revision = 0,
        });

        draftResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var draft = await draftResponse.Content.ReadFromJsonAsync<TastePreferencesDto>();
        draft.ShouldNotBeNull();
        draft.Status.ShouldBe(TastePreferencesStatus.Draft);
        draft.Revision.ShouldBe(1);
        draft.CompletedAt.ShouldBeNull();
        draft.Moods.ShouldBe(["laugh"]);

        // 2. Transition from draft to completed with revision 1
        var completedResponse = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "completed",
            moods = new[] { "laugh", "chill" },
            worlds = new[] { "scifi", "fantasy" },
            themes = new[] { "cyberpunk", "timeLoop" },
            decisionFactor = "surprise",
            revision = 1,
        });

        completedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var completed = await completedResponse.Content.ReadFromJsonAsync<TastePreferencesDto>();
        completed.ShouldNotBeNull();
        completed.Status.ShouldBe(TastePreferencesStatus.Completed);
        completed.Revision.ShouldBe(2);
        completed.CompletedAt.ShouldNotBeNull();
        completed.DecisionFactor.ShouldBe("surprise");
        completed.Moods.ShouldBe(["laugh", "chill"]);

        // 3. Verify via GET
        var getResponse = await client.GetFromJsonAsync<TastePreferencesDto>("/me/taste-preferences");
        getResponse.ShouldNotBeNull();
        getResponse.Status.ShouldBe(TastePreferencesStatus.Completed);
        getResponse.Revision.ShouldBe(2);
        getResponse.CompletedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task Put_skipped_clears_responses_and_completed_at_is_null()
    {
        var (client, _) = await SignedInAsync();

        // Save skipped
        var response = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "skipped",
            moods = new[] { "laugh" }, // Even if client sends selections, backend clears them
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var preferences = await response.Content.ReadFromJsonAsync<TastePreferencesDto>();

        preferences.ShouldNotBeNull();
        preferences.Status.ShouldBe(TastePreferencesStatus.Skipped);
        preferences.Moods.ShouldBeEmpty();
        preferences.Worlds.ShouldBeEmpty();
        preferences.Themes.ShouldBeEmpty();
        preferences.DecisionFactor.ShouldBeNull();
        preferences.CompletedAt.ShouldBeNull();
        preferences.Revision.ShouldBe(1);
    }

    [Fact]
    public async Task Put_with_invalid_id_or_duplicates_or_exceeding_limits_is_rejected()
    {
        var (client, _) = await SignedInAsync();

        // Unknown mood ID
        var invalidMood = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new[] { "invalid_mood" },
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });
        invalidMood.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Duplicate world ID
        var duplicateWorld = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new string[0],
            worlds = new[] { "scifi", "scifi" },
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });
        duplicateWorld.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Exceeding themes limit (> 3)
        var limitExceeded = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new string[0],
            worlds = new string[0],
            themes = new[] { "cyberpunk", "coldWar", "plotTwist", "dystopia" },
            decisionFactor = (string?)null,
            revision = 0,
        });
        limitExceeded.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Missing fields when status is completed
        var missingCompletedFields = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "completed",
            moods = new string[0], // Empty moods
            worlds = new[] { "scifi" },
            themes = new[] { "cyberpunk" },
            decisionFactor = "surprise",
            revision = 0,
        });
        missingCompletedFields.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Put_with_unsupported_questionnaire_version_or_not_started_is_rejected()
    {
        var (client, _) = await SignedInAsync();

        // Unsupported questionnaire version
        var invalidVersion = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 2,
            status = "draft",
            moods = new string[0],
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });
        invalidVersion.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // Writing not_started directly is prohibited
        var notStartedAttempt = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "not_started",
            moods = new string[0],
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });
        notStartedAttempt.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Taste_preferences_endpoints_require_authentication()
    {
        var unauthenticated = factory.CreateClient();

        var getResponse = await unauthenticated.GetAsync("/me/taste-preferences");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var putResponse = await unauthenticated.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new string[0],
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });
        putResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task User_isolation_is_enforced()
    {
        var (userA, _) = await SignedInAsync();
        var (userB, _) = await SignedInAsync();

        // User A sets draft
        await userA.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new[] { "laugh" },
            worlds = new[] { "scifi" },
            themes = new[] { "cyberpunk" },
            decisionFactor = (string?)null,
            revision = 0,
        });

        // User B fetches their own preferences - should still be not_started
        var userBPrefs = await userB.GetFromJsonAsync<TastePreferencesDto>("/me/taste-preferences");
        userBPrefs.ShouldNotBeNull();
        userBPrefs.Status.ShouldBe(TastePreferencesStatus.NotStarted);
        userBPrefs.Revision.ShouldBe(0);

        // User A's preferences are intact
        var userAPrefs = await userA.GetFromJsonAsync<TastePreferencesDto>("/me/taste-preferences");
        userAPrefs.ShouldNotBeNull();
        userAPrefs.Status.ShouldBe(TastePreferencesStatus.Draft);
        userAPrefs.Revision.ShouldBe(1);
    }

    [Fact]
    public async Task Stale_revision_is_rejected_with_conflict()
    {
        var (client, _) = await SignedInAsync();

        // Create first revision
        await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new[] { "laugh" },
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });

        // Stale update with revision 0 instead of current revision 1
        var staleResponse = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new[] { "chill" },
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 0,
        });

        staleResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var conflictBody = await staleResponse.Content.ReadFromJsonAsync<ConflictResponse>();
        conflictBody.ShouldNotBeNull();
        conflictBody.Error.ShouldBe("revision_mismatch");
        conflictBody.CurrentRevision.ShouldBe(1);
    }

    [Fact]
    public async Task Initial_creation_with_non_zero_revision_is_rejected_with_conflict()
    {
        var (client, _) = await SignedInAsync();

        var response = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "draft",
            moods = new[] { "laugh" },
            worlds = new string[0],
            themes = new string[0],
            decisionFactor = (string?)null,
            revision = 5,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var conflictBody = await response.Content.ReadFromJsonAsync<ConflictResponse>();
        conflictBody.ShouldNotBeNull();
        conflictBody.Error.ShouldBe("revision_mismatch");
        conflictBody.CurrentRevision.ShouldBe(0);
    }

    [Fact]
    public async Task Safe_idempotent_retry_of_identical_request_succeeds()
    {
        var (client, _) = await SignedInAsync();

        var requestBody = new
        {
            questionnaireVersion = 1,
            status = "completed",
            moods = new[] { "laugh" },
            worlds = new[] { "scifi" },
            themes = new[] { "cyberpunk" },
            decisionFactor = "surprise",
            revision = 0,
        };

        // First attempt
        var firstResponse = await client.PutAsJsonAsync("/me/taste-preferences", requestBody);
        firstResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var first = await firstResponse.Content.ReadFromJsonAsync<TastePreferencesDto>();
        first!.Revision.ShouldBe(1);

        // Immediate retry with exact same request payload and original revision 0
        var retryResponse = await client.PutAsJsonAsync("/me/taste-preferences", requestBody);
        retryResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var retried = await retryResponse.Content.ReadFromJsonAsync<TastePreferencesDto>();
        retried!.Revision.ShouldBe(1);
        retried.Status.ShouldBe(TastePreferencesStatus.Completed);
    }

    [Fact]
    public async Task Deleting_account_cascades_and_removes_taste_preferences()
    {
        var (client, _) = await SignedInAsync();

        // Create preferences
        var putResponse = await client.PutAsJsonAsync("/me/taste-preferences", new
        {
            questionnaireVersion = 1,
            status = "completed",
            moods = new[] { "laugh" },
            worlds = new[] { "scifi" },
            themes = new[] { "cyberpunk" },
            decisionFactor = "surprise",
            revision = 0,
        });
        putResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var saved = await putResponse.Content.ReadFromJsonAsync<TastePreferencesDto>();

        // Delete account
        var deleteResponse = await client.DeleteAsync("/me");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Verify row is gone from database
        await using var context = factory.CreateContext();
        (await context.TastePreferences.AnyAsync(p => p.UserId == saved!.UserId)).ShouldBeFalse();
    }

    private Task<MovieApiFactory.SignedInUser> SignedInAsync() => factory.SignedInAsync();

    private sealed record ConflictResponse(string Error, string Message, int CurrentRevision);
}
