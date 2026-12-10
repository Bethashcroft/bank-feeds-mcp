namespace BankFeeds.Core.Statements;

public sealed record QuarantinedRow(long LineNumber, string RawLine, string Reason, DateOnly? BookedOn = null);
