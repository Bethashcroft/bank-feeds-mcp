namespace BankFeeds.Core.Statements;

public static class StatementReader
{
    public static Statement Read(StatementFile file) =>
        file.TryReadText(out var text) ? CsvStatement.Read(text) : Statement.Rejected("The file is not UTF-8 text.");
}
