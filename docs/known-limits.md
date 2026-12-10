# Known limits

These are things the project doesn't handle, found while building and reviewing it. None of them loses or double-counts anything in the fake data it comes with.

## Loading statements

- **Identical payments split between files.** If two Larkspur or Copperbeech files each hold one of two identical payments from the same day, only one is counted. Those banks give a date but no time, so the second looks like a duplicate. Files that cover whole days are fine. Harbourline gives a time, so it isn't affected.
- **A payment that changes between files.** Payments in overlapping files are matched on their date, amount, currency and description, plus the time for Harbourline. If any of those changes, for example when a bank changes its format, the payment is counted twice.
- **A corrected row still shows as held back.** Loading a corrected file adds the payment, but the old warning stays.
- **The same bad row in two files is held back twice,** once for each file.
- **Files that can't be read are logged again** each time the loader runs.
- **Mistyped future dates aren't caught.** A payment dated 2062 stretches the report to 2062 and fills the answers with warnings about empty months. "This month" then means a month in 2062, so the real latest month is only checked if you ask for it by name. An opening date in December 9999 stops the report from working.

## Exchange rates

- **A rate added later doesn't bring rows back.** Rows held back because there was no rate for their month stay held back, as their file counts as already loaded.
- **Removing a rate isn't noticed.** The database keeps the old rate, but new rows for that month are held back. Nothing is guessed.
- **Foreign money isn't revalued.** It keeps the value in pounds from the month it arrived.

## Reports and signals

- **The cash flow starts once every account is open,** so earlier months of older accounts aren't shown.
- **A partly loaded month isn't noticed.** The warning only appears when an account has no payments at all in a full month. Larkspur and Copperbeech statements include a running balance that could reveal a gap, but it isn't checked. The one exception is the latest month, which gets a warning if no account has payments up to its last day.
- **A quiet account looks like a missing statement.** Any full month with no payments in an account gets a warning, even if nothing happened.
- **Names are matched by spelling.** The payment type and invoice number are ignored, but two spellings of a supplier's name count as two suppliers.
- **A new supplier can be missed** if its account has no payments in one of the three months before. The answer's warnings name the account and the month.

## Upgrading

- **A database from an early version has to be recreated.** Run `docker compose down --volumes`, then `docker compose up`. A fresh copy isn't affected.
