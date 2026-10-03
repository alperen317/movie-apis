using Mediator;

using Movie.Application.Abstractions.Account;

namespace Movie.Application.Features.Account;

public sealed record GetTastePreferencesQuery(Guid UserId) : IRequest<TastePreferencesDto>;

public sealed class GetTastePreferencesQueryHandler(ITastePreferencesStore store)
    : IRequestHandler<GetTastePreferencesQuery, TastePreferencesDto>
{
    public async ValueTask<TastePreferencesDto> Handle(
        GetTastePreferencesQuery query,
        CancellationToken cancellationToken)
    {
        var existing = await store.GetByUserIdAsync(query.UserId, cancellationToken);

        return existing is null
            ? TastePreferencesDto.Default(query.UserId)
            : TastePreferencesDto.From(existing);
    }
}
