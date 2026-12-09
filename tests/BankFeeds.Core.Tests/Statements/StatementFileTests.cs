using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class StatementFileTests
{
    [Fact]
    public void Drops_a_byte_order_mark_so_the_first_header_still_matches()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, .. "Date,Description\n"u8];

        Assert.True(StatementFile.FromBytes("2026-04.csv", bytes).TryReadText(out var text));
        Assert.Equal("Date,Description\n", text);
    }

    [Fact]
    public void Refuses_text_that_is_not_utf8_rather_than_garbling_it()
    {
        byte[] windows1252 = [.. "CAF"u8, 0xC9, .. " "u8, 0xA3, .. "5"u8];

        Assert.False(StatementFile.FromBytes("2026-04.csv", windows1252).TryReadText(out _));
    }

    [Fact]
    public void Refuses_text_that_is_not_utf8_even_after_a_byte_order_mark()
    {
        byte[] windows1252 = [0xEF, 0xBB, 0xBF, .. "CAF"u8, 0xC9, .. " "u8, 0xA3, .. "5"u8];

        Assert.False(StatementFile.FromBytes("2026-04.csv", windows1252).TryReadText(out _));
    }

    [Fact]
    public void Fingerprints_the_exact_bytes_of_the_file()
    {
        var file = StatementFile.FromBytes("2026-04.csv", "abc"u8.ToArray());

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", file.Sha256);
    }
}
