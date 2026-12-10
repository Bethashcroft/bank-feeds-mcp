using System.ComponentModel;
using BankFeeds.Data;
using BankFeeds.Mcp.Answers;
using ModelContextProtocol.Server;
using Npgsql;

namespace BankFeeds.Mcp;

[McpServerToolType]
public sealed class BankFeedTools(NpgsqlDataSource db)
{
    const string FromMonth = "First month to include, such as 2026-07. Leave it out to start at the first month loaded.";
    const string ToMonth = "Last month to include, such as 2026-09. Leave it out to end at the last month loaded.";

    const string OneMonth = "The month to check, such as 2026-07. Leave it out to check the latest month loaded.";
    const string PartOfName = "Part of a customer's or supplier's name, such as oakfield. Leave it out to list everyone.";

    [McpServerTool(Name = "list_accounts", Title = "List accounts", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the business's bank accounts, with the balance of each in pounds and the dates its transactions cover.")]
    public async Task<AccountsAnswer> ListAccounts() => AccountsAnswer.For(await LedgerReader.Read(db));

    [McpServerTool(Name = "get_cash_flow", Title = "Get cash flow", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Shows how cash moved: opening cash, income, spending, net and closing cash, for each month and for the whole period. Give both months to ask about part of the year.")]
    public async Task<CashFlowAnswer> GetCashFlow([Description(FromMonth)] string? from = null, [Description(ToMonth)] string? to = null)
    {
        var asked = MonthRange.Parse(from, to);
        return CashFlowAnswer.For(await LedgerReader.Read(db), asked);
    }

    [McpServerTool(Name = "get_signals", Title = "Get signals", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Finds changes in one month that are worth a closer look: cash falling, a regular customer's payment arriving late, or a new large supplier. An empty list means none of those three was found, not that nothing is wrong.")]
    public async Task<SignalsAnswer> GetSignals([Description(OneMonth)] string? month = null)
    {
        var asked = MonthRange.ReadMonth("month", month);
        return SignalsAnswer.For(await LedgerReader.Read(db), asked);
    }

    [McpServerTool(Name = "get_transactions", Title = "Get transactions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the payments behind a figure, biggest first, with their total income and spending. Use it to find out which customers or suppliers caused a change.")]
    public async Task<TransactionsAnswer> GetTransactions(
        [Description(FromMonth)] string? from = null,
        [Description(ToMonth)] string? to = null,
        [Description(PartOfName)] string? name = null)
    {
        var asked = MonthRange.Parse(from, to);
        return TransactionsAnswer.For(await LedgerReader.Read(db), asked, name);
    }

    [McpServerTool(Name = "get_data_quality", Title = "Get data quality", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Says how far the figures can be trusted: how many rows were loaded, skipped as duplicates or held back, why each row was held back, and which files could not be read.")]
    public async Task<DataQualityAnswer> GetDataQuality() =>
        DataQualityAnswer.For(await LedgerReader.Read(db), await DataQualityReader.Read(db));

    [McpServerTool(Name = "get_definitions", Title = "Get definitions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Explains what income, spending, cash, month-end and the other terms mean in these answers, and which dates count as this month and last quarter.")]
    public async Task<DefinitionsAnswer> GetDefinitions() => DefinitionsAnswer.For(await LedgerReader.Read(db));
}
