# JobTrack

A job application tracker with two AI features:

- **Posting import** — paste a job posting and get role, company, location, salary, required and nice-to-have skills, and years of experience as an editable form. Nothing is saved until you review it.
- **Skill match** — each required skill is labelled Matched, Partial or Missing against your resumes, with the resume line that supports it. Evidence is verified in C#: the model can only quote lines that vector search actually retrieved.

Plus the basics: a drag-and-drop application board (Saved → Applied → Interviewing → Offer / Rejected), follow-up reminders, status history, and a resume library.

> Status: in development.

## Stack

| Layer | Technology |
| --- | --- |
| Web | Angular 22, standalone components, signals, Angular CDK drag-and-drop, Angular Material |
| API | ASP.NET Core Web API on .NET 10, minimal APIs, ASP.NET Core Identity (cookie auth) |
| Data | PostgreSQL 17 + pgvector, EF Core 10 |
| AI | Azure OpenAI via Microsoft.Extensions.AI (`IChatClient`, `IEmbeddingGenerator`) |
| Tests | xUnit, Testcontainers, Angular CLI test runner |
| Deploy | Docker, GitHub Actions |

## Repository layout

```
src/JobTrack.Api/     ASP.NET Core API, Identity, serves the built Angular app
src/JobTrack.Core/    Entities, services, interfaces (no infrastructure dependencies)
src/JobTrack.Data/    EF Core DbContext, migrations, pgvector search
tests/JobTrack.Tests/ Unit and integration tests
web/                  Angular app
eval/labels.csv       Hand-labelled skills per posting, for the accuracy check
```

## Running locally

Prerequisites: .NET 10 SDK, Node.js LTS, Docker Desktop.

```bash
# 1. Database (PostgreSQL 17 + pgvector)
docker compose up -d

# 2. API — connection string lives in user-secrets, not appsettings
cd src/JobTrack.Api
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=jobtrack;Username=jobtrack;Password=localdev"
cd ../..
dotnet tool restore
dotnet run --project src/JobTrack.Api      # http://localhost:5240

# 3. Web (proxies /api to the API)
cd web && npm install && npm start         # http://localhost:4200
```

Tests: `dotnet test` and `cd web && npx ng test`.

## Accuracy

Skill recall and precision on 30 hand-labelled postings will be reported here.
