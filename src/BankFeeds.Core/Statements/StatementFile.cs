using System.Security.Cryptography;
using System.Text;

namespace BankFeeds.Core.Statements;

public sealed record StatementFile(string Name, string Sha256, byte[] Bytes)
{
    static readonly Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true);

    public static StatementFile Load(string path) => FromBytes(Path.GetFileName(path), File.ReadAllBytes(path));

    public static StatementFile FromBytes(string name, byte[] bytes) =>
        new(name, Convert.ToHexStringLower(SHA256.HashData(bytes)), bytes);

    public bool TryReadText(out string text)
    {
        try
        {
            using var reader = new StreamReader(new MemoryStream(Bytes), StrictUtf8, detectEncodingFromByteOrderMarks: true);
            text = reader.ReadToEnd();
            return true;
        }
        catch (DecoderFallbackException)
        {
            text = "";
            return false;
        }
    }
}
