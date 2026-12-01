using System.Globalization;
using BlockchainStarter.Domain.Cryptography;

namespace BlockchainStarter.Domain.Transactions;

/// <summary>
/// A signed value transfer on the chain.
/// Includes an account <see cref="Nonce"/> so a signed transaction cannot be
/// replayed a second time.
/// </summary>
public sealed class Transaction
{
    public const string CoinbaseSender = "COINBASE";

    public string Id { get; set; } = string.Empty;

    public string SenderAddress { get; set; } = string.Empty;

    public string SenderPublicKey { get; set; } = string.Empty;

    public string RecipientAddress { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public decimal Fee { get; set; }

    public long Nonce { get; set; }

    public DateTime TimestampUtc { get; set; }

    public string? Data { get; set; }

    public string Signature { get; set; } = string.Empty;

    public int? BlockIndex { get; set; }

    public int PositionInBlock { get; set; }

    public bool IsCoinbase =>
        string.Equals(SenderAddress, CoinbaseSender, StringComparison.Ordinal);

    public string BuildCanonicalSigningPayload()
    {
        DateTime utc = DateTime.SpecifyKind(TimestampUtc, DateTimeKind.Utc);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{SenderAddress}|{SenderPublicKey}|{RecipientAddress}|{Amount:0.00000000}|{Fee:0.00000000}|{Nonce}|{utc:O}|{Data ?? string.Empty}");
    }

    public byte[] ComputeSigningHashBytes() =>
        Hash256.ComputeBytes(BuildCanonicalSigningPayload());

    public string ComputeTransactionId() =>
        Hash256.Compute(string.Concat(BuildCanonicalSigningPayload(), "|", Signature));

    public static Transaction CreateCoinbase(
        string minerAddress,
        decimal reward,
        int blockIndex,
        DateTime timestampUtc)
    {
        var tx = new Transaction
        {
            SenderAddress = CoinbaseSender,
            SenderPublicKey = string.Empty,
            RecipientAddress = minerAddress,
            Amount = reward,
            Fee = 0m,
            Nonce = blockIndex,
            TimestampUtc = timestampUtc,
            Data = $"Block #{blockIndex} reward",
            Signature = "COINBASE",
            BlockIndex = blockIndex,
        };

        tx.Id = tx.ComputeTransactionId();
        return tx;
    }

    public static Transaction CreateSigned(
        string privateKeyHex,
        string recipientAddress,
        decimal amount,
        decimal fee,
        long nonce,
        DateTime timestampUtc,
        string? data = null)
    {
        string publicKeyHex = WalletCrypto.GetPublicKeyFromPrivateKey(privateKeyHex);
        string senderAddress = WalletCrypto.DeriveAddressFromPublicKeyHex(publicKeyHex);

        var tx = new Transaction
        {
            SenderAddress = senderAddress,
            SenderPublicKey = publicKeyHex,
            RecipientAddress = recipientAddress,
            Amount = Math.Round(amount, 8),
            Fee = Math.Round(fee, 8),
            Nonce = nonce,
            TimestampUtc = timestampUtc,
            Data = data,
        };

        tx.Signature = WalletCrypto.SignHash(privateKeyHex, tx.ComputeSigningHashBytes());
        tx.Id = tx.ComputeTransactionId();

        return tx;
    }

    public bool HasValidSignatureAndSender()
    {
        if (IsCoinbase)
        {
            return string.IsNullOrEmpty(SenderPublicKey) && Fee == 0m && Amount > 0m;
        }

        try
        {
            string derivedAddress = WalletCrypto.DeriveAddressFromPublicKeyHex(SenderPublicKey);

            if (!string.Equals(derivedAddress, SenderAddress, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return WalletCrypto.VerifyHash(SenderPublicKey, ComputeSigningHashBytes(), Signature);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
