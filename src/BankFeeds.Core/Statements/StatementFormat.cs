using BankFeeds.Core.Cleaning;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public delegate BankTransaction TransactionFromRow(CsvReader row, RowCheck check);

public sealed record StatementFormat(string Name, string Bank, IReadOnlyList<string> Header, TransactionFromRow ToTransaction);
