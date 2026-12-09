using System.Globalization;
using System.Text.RegularExpressions;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Setup;
using CsvHelper;

namespace BankFeeds.Core.Rates;

public static partial class ExchangeRatesFile
{
    const string FileName = "exchange_rates.csv";
    const decimal HighestRate = 10m;
    static readonly string[] Header = ["currency", "month", "gbp_per_unit"];

    public static ExchangeRates Load(string folder) => Read(SetupCsv.Load(folder, FileName));

    public static ExchangeRates Read(string csv) => new(EachMonthOnce(SetupCsv.Read(csv, FileName, Header, RateOn)));

    static ExchangeRate RateOn(CsvReader row) => new(
        CurrencyOn(row.GetString("currency"), row.LineNumber),
        MonthOn(row.GetString("month"), row.LineNumber),
        GbpPerUnitOn(row.GetString("gbp_per_unit"), row.LineNumber));

    static string CurrencyOn(string text, long line)
    {
        if (!Currency.IsCode(text))
            throw Problem(line, $"\"{text}\" is not a three-letter currency code.");
        return text == Currency.Reporting ? throw Problem(line, $"{Currency.Reporting} needs no rate.") : text;
    }

    static DateOnly MonthOn(string text, long line) =>
        DateOnly.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month
            : throw Problem(line, $"month \"{text}\" is not in the form yyyy-MM.");

    static decimal GbpPerUnitOn(string text, long line) =>
        RateShape().IsMatch(text) && decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var rate) && rate > 0 && rate <= HighestRate
            ? rate
            : throw Problem(line, $"rate \"{text}\" should be a number above 0 and no more than {HighestRate.ToString(CultureInfo.InvariantCulture)}, with at most 8 decimal places.");

    static List<ExchangeRate> EachMonthOnce(List<ExchangeRate> rates)
    {
        var repeated = rates.GroupBy(rate => (rate.Currency, rate.Month)).FirstOrDefault(group => group.Count() > 1);
        return repeated is null
            ? rates
            : throw new SetupException($"{FileName} lists the {repeated.Key.Currency} rate for {repeated.Key.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture)} more than once.");
    }

    static SetupException Problem(long line, string problem) => new($"{FileName} line {line}: {problem}");

    [GeneratedRegex(@"^[0-9]{1,2}(\.[0-9]{1,8})?\z")]
    private static partial Regex RateShape();
}
