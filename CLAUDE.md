# JobTrack

Full-stack job application tracker with AI posting extraction and resume matching. Public repo.
Design doc: https://claude.ai/artifact/KYrQorjQihFvSvD6VRM5gu

## Stack
- API: ASP.NET Core Web API, .NET 10 (pinned in `global.json`), minimal APIs, EF Core 10, PostgreSQL 17 + pgvector, ASP.NET Core Identity (cookie auth via `MapIdentityApi`)
- AI: Microsoft.Extensions.AI (`IChatClient`, `IEmbeddingGenerator`) over Azure OpenAI
- Web: Angular 22, standalone components, signals, Angular CDK drag-drop, Angular Material
- Tests: xUnit (+ Testcontainers for integration tests); Angular tests with the CLI default runner (Vitest)
- Deploy: one Docker image (API serves the built Angular app), Docker Compose on an Azure Linux VM, GitHub Actions

## Layout
- `src/JobTrack.Core` — entities, records, service interfaces and implementations. No EF Core, ASP.NET or Azure references.
- `src/JobTrack.Data` — `AppDbContext`, entity configurations, migrations, pgvector search.
- `src/JobTrack.Api` — `Program.cs`, endpoint groups under `/api`, DI wiring.
- `tests/JobTrack.Tests` — unit and integration tests.
- `web/` — Angular app; `proxy.conf.json` forwards `/api` to http://localhost:5240.

## Commands
- `docker compose up -d` — Postgres + pgvector on localhost:5432
- `dotnet tool restore` then `dotnet ef ...` — EF tooling pinned to 10.x in `dotnet-tools.json`
- `dotnet ef migrations add <Name> -p src/JobTrack.Data -s src/JobTrack.Api`
- `dotnet build && dotnet test`
- `dotnet run --project src/JobTrack.Api` — API on http://localhost:5240
- `cd web && npm start` — Angular on http://localhost:4200

## Rules
- Never commit secrets or real resumes; read connection strings and Azure keys from user-secrets / env vars.
- NuGet versions live only in `Directory.Packages.props`. Stay on 10.x packages (11.x targets .NET 11).
- AI output is a suggestion: the user reviews extracted fields before saving.
- Match evidence must be one of the retrieved resume lines; verify in C#.
- Use a fake IChatClient in unit tests; no Azure calls in tests.
- Every query is scoped to the signed-in user.
- Registration is invite-only (`Auth:AllowedEmails`).
- Small PRs: one feature per branch, tests pass before commit.
- Explain the plan before writing code; wait for my OK.
