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

    [McpServerTool(Name = "get_data_quality", Title = "Get data quality", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Says how far the figures can be trusted: how many rows were loaded, skipped as duplicates or held back, why each row was held back, and which files could not be read.")]
    public async Task<DataQualityAnswer> GetDataQuality() =>
        DataQualityAnswer.For(await LedgerReader.Read(db), await DataQualityReader.Read(db));

    [McpServerTool(Name = "get_definitions", Title = "Get definitions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Explains what income, spending, cash, month-end and the other terms mean in these answers, and which dates count as this month and last quarter.")]
    public async Task<DefinitionsAnswer> GetDefinitions() => DefinitionsAnswer.For(await LedgerReader.Read(db));
}
