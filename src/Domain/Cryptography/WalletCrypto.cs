using System.Security.Cryptography;

namespace BlockchainStarter.Domain.Cryptography;

public sealed record WalletKeyPair(
    string Address,
    string PublicKeyHex,
    string PrivateKeyHex);

/// <summary>
/// ECDSA (NIST P-256) key generation, address derivation, and digital signatures.
/// Addresses are derived deterministically as <c>0x</c> + the last 20 bytes of
/// <c>SHA-256(SubjectPublicKeyInfo)</c>, preventing address spoofing.
/// </summary>
public static class WalletCrypto
{
    public static WalletKeyPair GenerateKeyPair()
    {
        using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        byte[] privateKey = ecdsa.ExportPkcs8PrivateKey();
        byte[] publicKey = ecdsa.ExportSubjectPublicKeyInfo();

        string publicKeyHex = Convert.ToHexStringLower(publicKey);
        string privateKeyHex = Convert.ToHexStringLower(privateKey);
        string address = DeriveAddress(publicKey);

        return new WalletKeyPair(address, publicKeyHex, privateKeyHex);
    }

    public static string GetPublicKeyFromPrivateKey(string privateKeyHex)
    {
        byte[] privateKeyBytes = Convert.FromHexString(privateKeyHex);

        using ECDsa ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(privateKeyBytes, out _);

        return Convert.ToHexStringLower(ecdsa.ExportSubjectPublicKeyInfo());
    }

    public static string DeriveAddressFromPublicKeyHex(string publicKeyHex)
    {
        byte[] publicKeyBytes = Convert.FromHexString(publicKeyHex);
        return DeriveAddress(publicKeyBytes);
    }

    public static string DeriveAddress(ReadOnlySpan<byte> publicKeySpki)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(publicKeySpki, hash);

        return string.Concat("0x", Convert.ToHexStringLower(hash.Slice(12, 20)));
    }

    public static string SignHash(string privateKeyHex, ReadOnlySpan<byte> hashToSign)
    {
        byte[] privateKeyBytes = Convert.FromHexString(privateKeyHex);

        using ECDsa ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(privateKeyBytes, out _);

        byte[] signature = ecdsa.SignHash(hashToSign, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return Convert.ToHexStringLower(signature);
    }

    public static bool VerifyHash(string publicKeyHex, ReadOnlySpan<byte> hashToVerify, string signatureHex)
    {
        if (string.IsNullOrWhiteSpace(publicKeyHex) || string.IsNullOrWhiteSpace(signatureHex))
        {
            return false;
        }

        try
        {
            byte[] publicKeyBytes = Convert.FromHexString(publicKeyHex);
            byte[] signatureBytes = Convert.FromHexString(signatureHex);

            using ECDsa ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(publicKeyBytes, out _);

            return ecdsa.VerifyHash(
                hashToVerify,
                signatureBytes,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch ( Exception )
        {
            return false;
        }
    }
}
