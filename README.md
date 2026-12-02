# DummyForge

[![CI](https://github.com/HusseinSKhazem/DummyForge/actions/workflows/ci.yml/badge.svg)](https://github.com/HusseinSKhazem/DummyForge/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Blazor](https://img.shields.io/badge/Blazor-Server-512BD4?logo=blazor&logoColor=white)

Mock REST APIs by pasting JSON. Mock URLs preserve the exact path structure of
the real API, so swapping from real to mock in client code is a single base-URL
change — no path rewriting, no SDK changes.

```
Real:  https://hussein.qa/mojservice/getresults
Mock:  https://dummyforge.app/mojservice/getresults
```

## What it does

- Create collections (each owns a URL prefix like `/mojservice`)
- Add endpoints (method + path + status code + headers + JSON body + latency)
- Path params via `:name` syntax (`/case/:id`, `/users/:userId/posts/:postId`)
- More specific matches win over param-heavy ones (`/users/me` beats `/users/:id` for `/users/me`)
- **Response scenarios** — cycle through several status/body pairs per endpoint (round-robin or random) to test error handling and retries
- **AI-generated responses** (optional) — Claude returns fresh values in the same JSON shape on every request; falls back to the static body when no API key is set
- Real-time hit log (last 50 requests per endpoint, headers + body)
- No login. Anonymous browser cookie scopes ownership invisibly.

## Tech

- .NET 10, Blazor Server
- SQLite (single `dummyforge.db` file, no separate database server)
- Monaco editor for JSON (CDN-loaded with textarea fallback)
- Serilog console logging
- xUnit + FluentAssertions for tests (resolver, services, validators)

## Run locally

```bash
dotnet run --project src/DummyForge.Web
```

Visit <http://localhost:5000>. The dashboard is at `/dashboard`. SQLite file is
created next to the binary on first boot and migrations apply automatically.

Run tests:

```bash
dotnet test
```

### Enabling AI responses (optional)

```bash
dotnet user-secrets set "Anthropic:ApiKey" "<your key>" --project src/DummyForge.Web
```

Or set the `Anthropic__ApiKey` environment variable. Without a key, endpoints serve their static body.

## Run with Docker

```bash
docker compose up --build -d
```

The app listens on `:8080`. Data persists in the `dummyforge-data` named volume.

## Project layout

```
src/DummyForge.Web/
  Components/
    Pages/         Home (landing), Dashboard
    Layout/        MainLayout, DashboardLayout
    Dashboard/    CollectionsSidebar, EndpointEditor, TestPanel, HitLogList, MonacoEditor
    Shared/        ConfirmModal, ToastHost, MethodPill
  Data/
    Entities/      Collection, MockEndpoint, HitLog
    Migrations/    EF Core migrations
    ApplicationDbContext.cs
  Services/
    CollectionService, EndpointService    user-facing CRUD
    MockResolver                          core path matching
    HitLogger                             channel-based, non-blocking
    SlugValidator, ReservedSlugs, HttpVerbs
    OwnerContext, DashboardState, ToastService
  HostedServices/
    HitLogDrainService        batch-inserts logs from the channel
    HitLogRetentionService    deletes logs older than 7 days daily
  Middleware/
    OwnerCookieMiddleware     issues an anonymous browser cookie
    MockServingEndpoint       catch-all that serves mocks
  wwwroot/js/                 Monaco loader + clipboard helpers
tests/DummyForge.Web.Tests/   MockResolver, services, validators
```

## How the mock URL resolves

1. Catch-all endpoint `/{collectionSlug}/{**path}` matches every method
2. Look up collection by slug (404 if not found)
3. Filter collection's endpoints by method
4. For each candidate, segment-match path; `:name` matches any single segment
5. Pick the match with the fewest path params (most specific wins)
6. Apply `LatencyMs` delay, response headers, status code, and body
7. Log the hit non-blocking via a bounded channel

## License

Personal flagship project. Add a license file before publishing.

## Contributing

Contributions are welcome — see [CONTRIBUTING.md](CONTRIBUTING.md). Planned features live in [TODO.md](TODO.md).

## License

[MIT](LICENSE)

