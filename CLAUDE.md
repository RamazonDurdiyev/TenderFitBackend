# TenderFit backend

.NET 10 implementation of the TenderFit backend spec (`backend-tz.md`, NestJS in the original); the HTTP
contract of spec §8 is normative and consumed unchanged by the Next.js frontend.

## Commands

```bash
dotnet build TenderFit.slnx                     # warnings are errors
dotnet test TenderFit.slnx                      # PostgreSQL tests need TEST_DATABASE_URL
dotnet format TenderFit.slnx --verify-no-changes
dotnet run --project src/TenderFit.Cli -- migrate | import [--dry-run] | classify-review
dotnet run --project src/TenderFit.Api          # http://localhost:4000/api, docs /api/docs
```

New migration (needs the `dotnet-ef` tool; `Microsoft.EntityFrameworkCore.Design` is already referenced by the CLI):
`dotnet ef migrations add <Name> --project src/TenderFit.Infrastructure --startup-project src/TenderFit.Cli --output-dir Persistence/Migrations`.
`ModelTests.Migrations_MatchTheModel` fails until the migration exists.

## Rules

- Domain references nothing (no Microsoft.*, no I/O); `ArchitectureTests` enforces it.
- Uzbek text only in `Domain/Localization/Uz.cs`; thresholds only in `Domain/Verdicts/Thresholds.cs`.
- Raw source field names only in `Infrastructure/Snapshots/RawRowMapper.cs`.
- Never guess missing data: an unknown input makes a signal `UNKNOWN`; a broken row is skipped and counted.
- No probabilities or chances in any response or text.
- Time: everything is UTC; source timestamps are Tashkent local (UTC+5); "now" comes from `IDataStateProvider`.
- Errors: throw from use cases/validators; `ApiExceptionHandler` is the only place that builds error responses.
- Style: file-scoped namespaces, primary constructors, collection expressions, records for DTOs,
  `[LoggerMessage]` for logs, `_camelCase` fields, no `!` without a comment saying why it is safe.
- Tests: xunit, `Method_Outcome_Condition` names, fixtures marked `SYNTHETIC`; boundaries tested on both sides.
