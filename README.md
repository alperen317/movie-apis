# Previously API

Previously API is the ASP.NET Core backend for the [Previously mobile app](https://github.com/alperen317/movie-expo). It stores watch history, episode progress, and shared lists in PostgreSQL. SignalR broadcasts changes to members of each shared list.

## Architecture

- `Movie.Api` exposes HTTP endpoints, OpenAPI documentation, and the SignalR hub.
- `Movie.Application` contains use cases, validation, and access rules.
- `Movie.Domain` defines the domain entities.
- `Movie.Infrastructure` implements EF Core persistence and realtime delivery.

The API targets .NET 10. See [MIGRATION.md](MIGRATION.md) for the Supabase migration and deployment notes.

## Run locally

With Docker Compose running:

```sh
docker compose up -d --build
```

- API health: http://localhost:5080/health
- API reference: http://localhost:5080/scalar/v1
- OpenAPI document: http://localhost:5080/openapi/v1.json

Set the mobile app's `EXPO_PUBLIC_API_BASE_URL` to this API. Use your computer's LAN address in place of `localhost` when testing on a physical device.

## Tests

```sh
dotnet test Movie.slnx
```

The integration suite needs a running Docker engine because it starts its own PostgreSQL container. For unit tests alone, run `dotnet test tests/Movie.Application.Tests`.
