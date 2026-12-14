# Bank Feeds MCP

[![CI](https://github.com/Bethashcroft/bank-feeds-mcp/actions/workflows/ci.yml/badge.svg)](https://github.com/Bethashcroft/bank-feeds-mcp/actions/workflows/ci.yml)

This takes messy statements from three banks, cleans them into one Postgres database, and lets Claude answer questions about the business's money. It's written in C# on .NET 10. All the data is fake: the banks and the business, Hollowmere Bakery, are made up.

Ask "Anything worrying this month?" and Claude finds cash down 48% in three months, a regular customer whose payment hasn't arrived, and a first payment of £7,450 to a new supplier.

**[See it live](https://bethashcroft.github.io/bank-feeds-mcp/)**: pick a month and see what changed. There's nothing to install, and you don't need Claude.

[![The live page: a chart of the bakery's cash, rising from December to August and falling sharply by November](src/BankFeeds.Mcp/wwwroot/preview.png)](https://bethashcroft.github.io/bank-feeds-mcp/)

<!-- GIF goes here: ![Claude answering "Anything worrying this month?"](docs/claude-demo.gif) -->

## How it works

```mermaid
flowchart LR
    files["CSV statements<br/>from three banks"] --> check{"Can the row<br/>be used?"}
    check -->|"yes"| transactions[("Transactions<br/>in Postgres")]
    check -->|"already loaded"| skipped["Skipped and<br/>counted"]
    check -->|"no"| held[("Held back<br/>with a reason")]
    transactions --> reports["Cash flow<br/>and signals"]
    held -->|"warnings"| reports
    reports --> server["MCP server<br/>(read-only)"]
    server <--> claude["Claude"]
    server --> page["Web page"]
```

1. **Read.** Every bank writes its statements differently, and one changes its format halfway through the year. The column headings decide which reader is used.

   | Bank | Date | Amount |
   |---|---|---|
   | Larkspur, to June | `01/06/2026` | `-2400.00` |
   | Larkspur, from July | `2026-07-01` | `"-2,400.00"`, under new column names |
   | Copperbeech | `02 Jun 2026` | `£940.06`, with separate columns for money in and money out |
   | Harbourline | `2026-06-01T22:00:00Z` | `536.38`, with a currency and `in` or `out` |

2. **Check.** A row that can't be used is held back with a reason. A payment that's already loaded is skipped.
3. **Report.** Cash flow by month, in pounds, using one set of definitions.
4. **Spot changes.** Falling cash, a regular customer paying late, or a new large supplier.
5. **Answer.** An MCP server gives Claude [six tools](src/BankFeeds.Mcp/BankFeedTools.cs): the accounts, the cash flow, the changes, the payments behind a figure, what's missing, and what each term means. A [web page](https://bethashcroft.github.io/bank-feeds-mcp/) shows the main answers to anyone without Claude.

## Try it

You need [Docker](https://docs.docker.com/get-started/get-docker/). This writes the fake statements, loads them and starts the server:

```
git clone https://github.com/Bethashcroft/bank-feeds-mcp.git
cd bank-feeds-mcp
docker compose up
```

When it's running, open `http://127.0.0.1:5080` to look around. To ask questions, connect [Claude Code](https://code.claude.com/docs) from another terminal:

```
claude mcp add --transport http bank-feeds http://127.0.0.1:5080/mcp
claude
```

Then ask:

- How did cash move last quarter?
- Anything worrying this month?
- Which rows were held back, and does it matter?

To remove it all afterwards, run `docker compose down --volumes --rmi local` and `claude mcp remove bank-feeds`.

## Choices worth a look

- **Every row read is accounted for.** It's loaded, skipped as a duplicate or held back, and [the database refuses an import](db/migrations/0003_duplicates.sql) where those don't add up. In the fake year, 736 + 2 + 11 = 749. An exact copy of a file, or one that can't be read, is logged as a whole file instead.
- **Overlapping files are handled.** Loading a file again changes no figures, and a file with overlapping dates only adds what's new, as long as each payment is written the same way in both. Two identical coffees in one day's statement still [count as two](src/BankFeeds.Core/Cleaning/Fingerprint.cs).
- **Each money term is defined in one place.** The [definitions](src/BankFeeds.Core/Definitions) decide what counts as income, spending or month-end, and every figure uses them.
- **Known gaps come with a warning.** Claude will repeat whatever it's told, so any answer with figures also says if rows were held back, a file couldn't be read or a month has nothing loaded.
- **The tools can't change anything.** The server signs in to Postgres with [a role that can only read](db/migrations/0009_reader_role.sql), and only your own computer can reach it.

## How it's tested

There are more than 300 tests. The database ones run against a real Postgres, and the MCP tools are called over HTTP by a real MCP client. One test checks all twelve months of the fake year and fails on a false alarm as well as a missed problem. Another checks that the web page and Claude are given the same figures.

I also had rules broken on purpose, to check that a test notices. On every push, [GitHub Actions](.github/workflows/ci.yml) runs the tests and, in a separate job, starts everything with Docker twice to check that the second run adds no payments. If both pass on the main branch, it publishes the page from the server it just tested.

To run the tests, you need Docker running and the .NET 10 SDK, version 10.0.400 or a later 10.0.4xx:

```
dotnet test
```

## How I built this with Claude

I built this as a portfolio project for a data engineering role. The job is taking data from banks and accounting systems, cleaning it, agreeing what the terms mean and serving it to AI agents. This is a small version of that, using bank statements only.

Claude wrote the code. I set [the rules it worked to](CLAUDE.md), agreed the plan before any code was written and what each money term means before the reports were built, and approved every commit. Each piece started with a failing test and was checked by a second Claude that wasn't allowed to change it.

What I learned:

- **Passing tests aren't enough.** The second Claude found real bugs in code that passed every test. One would have read `-4,20`, the European way of writing -4.20, as -420.
- **Fixes need checking too.** One fix caused a new problem, and only the next review caught it.
- **Breaking the code shows what the tests miss.** Some rules could be broken without any test failing. Those have tests now.

## Known limits

- For two of the banks, if two identical payments on the same day are split between two files, only one is counted.
- If a payment's wording, date or amount changes between two overlapping files, it's counted twice.
- A month that's only partly loaded isn't noticed. The warning appears when an account has nothing at all for a month.
- Loading a corrected file adds the missing payment, but the old warning stays.
- A mistyped future date isn't caught, and it changes which month "this month" means.

The [full list](docs/known-limits.md) explains these and the smaller ones.
