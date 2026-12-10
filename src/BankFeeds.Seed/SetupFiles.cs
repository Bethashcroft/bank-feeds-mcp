using System.Globalization;
using BankFeeds.Core.Statements;

namespace BankFeeds.Seed;

static class SetupFiles
{
    static readonly (string Month, decimal GbpPerEuro)[] EuroRates =
    [
        ("2025-12", 0.8390m),
        ("2026-01", 0.8410m),
        ("2026-03", 0.8500m),
        ("2026-04", 0.8600m),
        ("2026-05", 0.8550m),
        ("2026-06", 0.8480m),
        ("2026-07", 0.8520m),
        ("2026-08", 0.8570m),
        ("2026-09", 0.8610m),
        ("2026-10", 0.8640m),
        ("2026-11", 0.8590m),
    ];

    public static SeedFile Accounts() => new("accounts.csv", CsvText.File(
    [
        CsvText.Line("id", "bank"),
        CsvText.Line(Ledger.CopperbeechSuppliers, Copperbeech.V1.Bank),
        CsvText.Line(Ledger.HarbourlineTakings, Harbourline.V1.Bank),
        CsvText.Line(Ledger.LarkspurCurrent, Larkspur.V1.Bank),
    ]));

    public static SeedFile ExchangeRates() => new("exchange_rates.csv", CsvText.File(
    [
        CsvText.Line("currency", "month", "gbp_per_unit"),
        .. EuroRates.Select(rate => CsvText.Line("EUR", rate.Month, rate.GbpPerEuro.ToString(CultureInfo.InvariantCulture))),
    ]));
}
