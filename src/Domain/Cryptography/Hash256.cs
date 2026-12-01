using System.Security.Cryptography;
using System.Text;

namespace BlockchainStarter.Domain.Cryptography;

/// <summary>
/// Double-SHA256 hashing utilities (SHA256(SHA256(data))).
/// Double hashing prevents length-extension attacks on raw SHA-256 and is the
/// standard construction used by Bitcoin for block headers and Merkle trees.
/// </summary>
public static class Hash256
{
    public static readonly string Zero = new('0', 64);

    public static string Compute(ReadOnlySpan<byte> data)
    {
        Span<byte> first = stackalloc byte[32];
        Span<byte> second = stackalloc byte[32];

        SHA256.HashData(data, first);
        SHA256.HashData(first, second);

        return Convert.ToHexStringLower(second);
    }

    public static string Compute(string utf8Text)
    {
        ArgumentNullException.ThrowIfNull(utf8Text);

        byte[] bytes = Encoding.UTF8.GetBytes(utf8Text);
        return Compute(bytes);
    }

    public static byte[] ComputeBytes(string utf8Text)
    {
        ArgumentNullException.ThrowIfNull(utf8Text);

        Span<byte> first = stackalloc byte[32];
        byte[] second = new byte[32];

        SHA256.HashData(Encoding.UTF8.GetBytes(utf8Text), first);
        SHA256.HashData(first, second);

        return second;
    }

    public static string Combine(string leftHex, string rightHex)
    {
        ArgumentNullException.ThrowIfNull(leftHex);
        ArgumentNullException.ThrowIfNull(rightHex);

        return Compute(string.Concat(leftHex, ":", rightHex));
    }
}
