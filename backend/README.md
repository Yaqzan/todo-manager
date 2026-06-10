# Backend — TodoApi

ASP.NET Core (.NET 10) Web API with EF Core + SQLite. See the [root README](../README.md) for architecture and trade-off notes.

## Run

```bash
dotnet run --project TodoApi
```

- API: http://localhost:5050/api/todos
- Interactive docs (dev): http://localhost:5050/scalar/v1
- OpenAPI document (dev): http://localhost:5050/openapi/v1.json
- Health: http://localhost:5050/health

In Development the app applies migrations and seeds sample data on startup; the SQLite file (`todos.db`) is created next to the project and is gitignored.

## Test

```bash
dotnet test
```

- `Unit/` — `TodoService` against in-memory SQLite (real SQL translation, no mocks).
- `Integration/` — `WebApplicationFactory` boots the real pipeline; asserts HTTP semantics (status codes, problem+json, Location headers, wire format).

## Migrations

`dotnet-ef` is pinned as a local tool (`.config/dotnet-tools.json`):

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project TodoApi
dotnet ef database update --project TodoApi
```

## Configuration

`appsettings.json`: connection string, CORS allowed origins, rate limit window. Override per environment or with environment variables (e.g. `ConnectionStrings__Default`).
