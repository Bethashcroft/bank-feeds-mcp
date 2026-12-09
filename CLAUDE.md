# CLAUDE.md

A portfolio project for a data engineering role. The job is taking data from banks and accounting systems, cleaning it, defining what terms mean (revenue, month-end, currency), spotting changes in a business's finances, and serving it to AI agents through MCP servers. This repo is a small version of that in C#.

## What it does

1. **Ingest:** read CSV statement exports from three made-up UK banks. Each bank uses its own format: different column names, different date formats, and either one signed amount or separate debit and credit columns.
2. **Normalise:** clean them into one transaction schema in Postgres. Handle duplicates (the same file imported twice, overlapping date ranges) and a bank changing its CSV format partway through.
3. **Data checks:** quarantine bad rows with a clear reason. Never drop a row silently. Keep an import log.
4. **Definitions:** one place defines income, spending, month-end and currency, so every number follows the same rules.
5. **Signals:** spot changes a banker would care about, such as cash falling month on month, a regular incoming payment arriving late, or a new large supplier.
6. **MCP server:** tools that let Claude answer questions like "how did cash move last quarter?" and "anything worrying this month?"

## Rules

- This is a public repo. Never use real bank data. All statements are fake, made by the seed script.
- Stack: .NET 10, the official MCP C# SDK, Postgres, xUnit. Use current versions and nothing deprecated. Check the current version before adding or upgrading a package.
- `docker compose up` runs everything with the fake data loaded.
- GitHub Actions runs the build and all tests on every push and pull request.
- Use plain names, small files and short functions.
- Write no comments in the code. If something needs explaining, give it a better name or split it up.
- Every row read from a file ends up in exactly one place: loaded, skipped as a duplicate, or quarantined with a reason.
- Income, spending, month-end and currency are defined in one place. No other code works them out again.

## How we work

1. **Talk first.** Before any code, show the plan: folder structure, schema, the slices in order, and a short "what could go wrong" list in which every risk says how it will be avoided. Wait for the owner's OK. If the work later needs to depart from the agreed plan, stop and say so before going on.
2. **Small slices.** Each slice works end to end before the next one starts.
3. **Failing test first.** Write the test, run it, and see it fail for the right reason. Then write the code that makes it pass.
4. **Before calling a slice done:** run all the tests and the build, review your own diff, and say honestly what was and wasn't tested.
5. **Never commit or push** unless the owner says so.

## Last slice: the README

The README is written for hiring managers. It needs a diagram, a space for a GIF of Claude using the MCP tools, how to run it, and a "How I built this with Claude" section.
