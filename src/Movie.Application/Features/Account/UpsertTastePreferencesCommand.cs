using Mediator;

using Movie.Application.Abstractions.Account;
using Movie.Domain.Users;

namespace Movie.Application.Features.Account;

public sealed record UpsertTastePreferencesCommand(
    Guid UserId,
    int QuestionnaireVersion,
    TastePreferencesStatus Status,
    string[] Moods,
    string[] Worlds,
    string[] Themes,
    string? DecisionFactor,
    int Revision) : IRequest<UpsertTastePreferencesResult>;

public enum UpsertTastePreferencesOutcome
{
    Success,
    Conflict,
}

public sealed record UpsertTastePreferencesResult(
    UpsertTastePreferencesOutcome Outcome,
    TastePreferencesDto? Preferences = null,
    int? CurrentRevision = null);

public sealed class UpsertTastePreferencesCommandHandler(ITastePreferencesStore store)
    : IRequestHandler<UpsertTastePreferencesCommand, UpsertTastePreferencesResult>
{
    public async ValueTask<UpsertTastePreferencesResult> Handle(
        UpsertTastePreferencesCommand command,
        CancellationToken cancellationToken)
    {
        var result = await store.UpsertAsync(
            new TastePreferencesUpsertCommand(
                command.UserId,
                command.QuestionnaireVersion,
                command.Status,
                command.Moods,
                command.Worlds,
                command.Themes,
                command.DecisionFactor,
                command.Revision),
            cancellationToken);

        return result.Outcome switch
        {
            TastePreferencesUpsertOutcome.Success => new UpsertTastePreferencesResult(
                UpsertTastePreferencesOutcome.Success,
                Preferences: TastePreferencesDto.From(result.Preferences!)),
            TastePreferencesUpsertOutcome.Conflict => new UpsertTastePreferencesResult(
                UpsertTastePreferencesOutcome.Conflict,
                CurrentRevision: result.CurrentRevision),
            _ => throw new InvalidOperationException($"Unexpected upsert outcome: {result.Outcome}"),
        };
    }
}
