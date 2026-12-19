# TenderFit backend

Answers one question for a supplier looking at an open lot on [etender.uzex.uz](https://etender.uzex.uz):
**"Bu tenderga kirsam arziydimi?"** — `KIR` / `EHTIYOT_BOL` / `KIRMA`, with the signals behind the
verdict, their evidence, sample sizes and links to the source records. It is advice, not a prediction:
no probabilities anywhere.

This is a .NET 10 implementation of `backend-tz.md`. The HTTP contract (§8) is implemented as specified,
so the Next.js frontend (`frontend-tz.md`) works against it unchanged.

## Quick start (no Docker)

Requirements: .NET SDK 10, PostgreSQL 16, and a snapshot folder written by the TenderFit fetcher.

```bash
createdb tenderfit                       # user/password as in .env.example
cp .env.example .env                     # then adjust DATABASE_URL and SNAPSHOT_DIR

dotnet run --project src/TenderFit.Cli -- migrate
dotnet run --project src/TenderFit.Cli -- import            # latest snapshot under SNAPSHOT_DIR
dotnet run --project src/TenderFit.Api                      # http://localhost:4000/api, docs at /api/docs
```

### CLI

| Command | What it does |
|---|---|
| `migrate` | Applies pending EF Core migrations. |
| `import [--snapshot <runId\|path>] [--allow-partial] [--dry-run]` | Verifies every file's SHA-256, validates and dedupes rows, derives categories, regions, outcomes and currencies, and upserts everything in **one transaction**. Refuses an unfinished snapshot unless `--allow-partial`. Prints counts, skip reasons and unmapped statuses/currencies. Importing the same snapshot twice changes nothing but the run's import time. |
| `classify-review [--snapshot …] [--count 30] [--seed 20261219]` | Prints a seeded random sample of titles with their categories, for checking the dictionary by eye. Needs no database. |

Exit codes: `0` success, `1` failure (configuration, snapshot, database), `2` usage error.

### Configuration

Environment variables, or a `.env` file found in the working directory or a parent (real environment
variables win). The API and CLI refuse to start on an invalid value, naming every problem at once.

| Variable | Default | |
|---|---|---|
| `DATABASE_URL` | — (required) | `postgresql://user:pass@host:5432/db` or an Npgsql connection string |
| `API_PORT` | `4000` | Ignored when `ASPNETCORE_URLS` / `--urls` is set |
| `WEB_ORIGIN` | `http://localhost:3000` | The only origin CORS allows |
| `SNAPSHOT_DIR` | `data/snapshots` | Root holding one folder per fetch run |
| `APP_CLOCK` | `snapshot` | `snapshot` (time frozen at the snapshot's fetch time), `system`, or an ISO-8601 instant |
| `LOG_LEVEL` | `info` | `trace` `debug` `info` `warn` `error` `fatal` |

## API

| Endpoint | |
|---|---|
| `GET /api/reference` | Categories, regions and defaults for the profile screen |
| `GET /api/lots` | Lots (open by default), paging; filters `category`, `region`, `closingInDays` (1–90), `verdict`; `sort` = `endAt` \| `newest` \| `budget` \| `match`; verdict badges when the three profile parameters are sent (`verdict` and `sort=match` require them) |
| `GET /api/lots/{ref}` | One lot by id (`529731`) or 14-digit display number |
| `POST /api/lots/{ref}/verdict` | Verdict, six signals, similar deals and checklist for a profile; stores nothing |
| `GET /api/stats/overview` | Counts of the imported data |
| `GET /api/health` | `200` when the database answers and a snapshot is imported, else `503` |

OpenAPI: `/api/docs/openapi.json`, Swagger UI: `/api/docs`. Every error uses
`{ "error": { "code", "message", "details": [{ "path", "issue" }] } }`, and unexpected errors are
logged with the request id and returned as a generic `INTERNAL_ERROR`. Logs are JSON on stdout.

## Architecture

```
src/
  TenderFit.Domain          Pure rules, no I/O, no framework references (enforced by a test):
                            verdict engine + thresholds, title classifier + dictionary, region/currency/
                            outcome maps, Uzbek texts (Localization/Uz.cs is the only source of them).
  TenderFit.Application     Use cases and the ports they need (repositories, snapshot reader, clock).
  TenderFit.Infrastructure  EF Core + Npgsql, migrations, snapshot files, configuration.
  TenderFit.Api             Minimal API endpoints, validation, DTO mapping, error handling, OpenAPI.
  TenderFit.Cli             migrate / import / classify-review.
tests/
  TenderFit.Domain.Tests          Every threshold from both sides, every UNKNOWN path, verdict precedence,
                                  classifier regressions from real false positives, architecture rule.
  TenderFit.Application.Tests     Statistics windows and exclusions, use cases, import validation.
  TenderFit.Infrastructure.Tests  Raw-row mapping, snapshot verification, configuration, SQL translation,
                                  PostgreSQL end-to-end (TEST_DATABASE_URL), real snapshot (TENDERFIT_SNAPSHOT_DIR).
  TenderFit.Api.Tests             Every endpoint and error code through the real HTTP pipeline.
```

Dependencies point inwards only: Api/Cli → Infrastructure → Application → Domain.
To tune the product, edit one file: thresholds in `Domain/Verdicts/Thresholds.cs`, wording in
`Domain/Localization/Uz.cs`, categories in `Domain/Classification/CategoryCatalog.cs`.

## Tests

```bash
dotnet test TenderFit.slnx
```

Two groups need outside resources and are skipped without them:

* `TEST_DATABASE_URL=postgresql://…` runs the PostgreSQL tests. Each run creates and drops its own
  `tenderfit_test_*` database, so it needs `CREATEDB`; the database named in the URL is never touched.
* `TENDERFIT_SNAPSHOT_DIR=…/data/snapshots` checks the importer and the classifier against real snapshots.

All other fixtures are synthetic and marked `SYNTHETIC`. CI (`.github/workflows/ci.yml`) runs the formatter,
build and all tests against a PostgreSQL service container.

## Where this differs from the spec

* **Stack.** .NET 10 / EF Core / PostgreSQL instead of NestJS / Prisma: the same data model, rules,
  thresholds, texts and HTTP contract. Zod schemas become C# validators that report the same issue codes
  (`too_small`, `invalid_type`, …).
* **One transaction per import** rather than per batch, so a failed import never leaves a run with half
  its rows. Rows are still written in batches of 500.
* **Tender currency is nullable.** An unrecognised currency is stored as `null` (budget signal `UNKNOWN`)
  instead of dropping the lot. A lot without a cost, title, dates or buyer TIN is skipped and counted.
* **Overview counts.** `tenders.unclassified`, `regionUnknown` and `byCategory` count open lots;
  `tenders.total` counts all of them.
* **Open decision §13.1** (demo category) is still open; the code is category-agnostic.
