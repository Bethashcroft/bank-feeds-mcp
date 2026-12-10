using System.Text.Json.Serialization;

namespace BankFeeds.Core.Signals;

[JsonConverter(typeof(JsonStringEnumConverter<SignalKind>))]
public enum SignalKind
{
    [JsonStringEnumMemberName("cash falling")]
    CashFalling,

    [JsonStringEnumMemberName("late payment")]
    LatePayment,

    [JsonStringEnumMemberName("new large supplier")]
    NewLargeSupplier,
}

public sealed record Signal(SignalKind Kind, string Summary, decimal Amount, string? Counterparty = null);
