using Movie.Application.Abstractions.Account;
using Movie.Application.Features.Account;
using Movie.Domain.Users;

using NSubstitute;

using Shouldly;

namespace Movie.Application.Tests;

public sealed class TastePreferencesHandlerTests
{
    private readonly ITastePreferencesStore _store = Substitute.For<ITastePreferencesStore>();

    [Fact]
    public async Task GetTastePreferences_returns_default_not_started_when_no_row_exists()
    {
        var userId = Guid.NewGuid();
        _store.GetByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns((TastePreferences?)null);

        var handler = new GetTastePreferencesQueryHandler(_store);
        var result = await handler.Handle(new GetTastePreferencesQuery(userId), CancellationToken.None);

        result.UserId.ShouldBe(userId);
        result.QuestionnaireVersion.ShouldBe(1);
        result.Status.ShouldBe(TastePreferencesStatus.NotStarted);
        result.Moods.ShouldBeEmpty();
        result.Worlds.ShouldBeEmpty();
        result.Themes.ShouldBeEmpty();
        result.DecisionFactor.ShouldBeNull();
        result.CompletedAt.ShouldBeNull();
        result.UpdatedAt.ShouldBeNull();
        result.Revision.ShouldBe(0);
    }

    [Fact]
    public async Task GetTastePreferences_returns_stored_preferences_when_row_exists()
    {
        var userId = Guid.NewGuid();
        var completedAt = DateTime.UtcNow;
        var updatedAt = DateTime.UtcNow;

        var stored = new TastePreferences
        {
            UserId = userId,
            QuestionnaireVersion = 1,
            Status = TastePreferencesStatus.Completed,
            Moods = ["laugh", "chill"],
            Worlds = ["scifi"],
            Themes = ["cyberpunk"],
            DecisionFactor = "surprise",
            CompletedAt = completedAt,
            UpdatedAt = updatedAt,
            Revision = 2,
        };

        _store.GetByUserIdAsync(userId, Arg.Any<CancellationToken>())
            .Returns(stored);

        var handler = new GetTastePreferencesQueryHandler(_store);
        var result = await handler.Handle(new GetTastePreferencesQuery(userId), CancellationToken.None);

        result.UserId.ShouldBe(userId);
        result.Status.ShouldBe(TastePreferencesStatus.Completed);
        result.Moods.ShouldBe(["laugh", "chill"]);
        result.Worlds.ShouldBe(["scifi"]);
        result.Themes.ShouldBe(["cyberpunk"]);
        result.DecisionFactor.ShouldBe("surprise");
        result.CompletedAt.ShouldBe(completedAt);
        result.UpdatedAt.ShouldBe(updatedAt);
        result.Revision.ShouldBe(2);
    }

    [Fact]
    public async Task Upsert_returns_success_and_maps_dto_properly()
    {
        var userId = Guid.NewGuid();
        var command = new UpsertTastePreferencesCommand(
            userId,
            QuestionnaireVersion: 1,
            Status: TastePreferencesStatus.Draft,
            Moods: ["laugh"],
            Worlds: ["scifi"],
            Themes: ["cyberpunk"],
            DecisionFactor: null,
            Revision: 0);

        var saved = new TastePreferences
        {
            UserId = userId,
            QuestionnaireVersion = 1,
            Status = TastePreferencesStatus.Draft,
            Moods = ["laugh"],
            Worlds = ["scifi"],
            Themes = ["cyberpunk"],
            DecisionFactor = null,
            Revision = 1,
        };

        _store.UpsertAsync(Arg.Any<TastePreferencesUpsertCommand>(), Arg.Any<CancellationToken>())
            .Returns(new TastePreferencesUpsertResult(TastePreferencesUpsertOutcome.Success, Preferences: saved));

        var handler = new UpsertTastePreferencesCommandHandler(_store);
        var result = await handler.Handle(command, CancellationToken.None);

        result.Outcome.ShouldBe(UpsertTastePreferencesOutcome.Success);
        result.Preferences.ShouldNotBeNull();
        result.Preferences.Status.ShouldBe(TastePreferencesStatus.Draft);
        result.Preferences.Revision.ShouldBe(1);
    }

    [Fact]
    public async Task Upsert_returns_conflict_when_store_detects_revision_mismatch()
    {
        var userId = Guid.NewGuid();
        var command = new UpsertTastePreferencesCommand(
            userId,
            QuestionnaireVersion: 1,
            Status: TastePreferencesStatus.Completed,
            Moods: ["laugh"],
            Worlds: ["scifi"],
            Themes: ["cyberpunk"],
            DecisionFactor: "surprise",
            Revision: 1); // Stale revision

        _store.UpsertAsync(Arg.Any<TastePreferencesUpsertCommand>(), Arg.Any<CancellationToken>())
            .Returns(new TastePreferencesUpsertResult(TastePreferencesUpsertOutcome.Conflict, CurrentRevision: 3));

        var handler = new UpsertTastePreferencesCommandHandler(_store);
        var result = await handler.Handle(command, CancellationToken.None);

        result.Outcome.ShouldBe(UpsertTastePreferencesOutcome.Conflict);
        result.Preferences.ShouldBeNull();
        result.CurrentRevision.ShouldBe(3);
    }
}
