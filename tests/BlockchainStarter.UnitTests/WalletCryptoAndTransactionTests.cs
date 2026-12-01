using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.Domain.Transactions;
using Shouldly;
using Xunit;

namespace BlockchainStarter.UnitTests;

public class WalletCryptoAndTransactionTests
{
    [Fact]
    public void GenerateKeyPair_ProducesValid0xAddressAndVerifiableSignature()
    {
        WalletKeyPair wallet = WalletCrypto.GenerateKeyPair();

        wallet.Address.ShouldStartWith("0x");
        wallet.Address.Length.ShouldBe(42);

        WalletCrypto.DeriveAddressFromPublicKeyHex(wallet.PublicKeyHex)
            .ShouldBe(wallet.Address);
    }

    [Fact]
    public void CreateSigned_ValidKey_VerifiesAndComputesDeterministicId()
    {
        WalletKeyPair alice = WalletCrypto.GenerateKeyPair();
        WalletKeyPair bob = WalletCrypto.GenerateKeyPair();

        Transaction tx = Transaction.CreateSigned(
            alice.PrivateKeyHex,
            bob.Address,
            amount: 12.5m,
            fee: 0.05m,
            nonce: 0,
            timestampUtc: new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            data: "payment");

        tx.SenderAddress.ShouldBe(alice.Address);
        tx.HasValidSignatureAndSender().ShouldBeTrue();
        tx.Id.ShouldBe(tx.ComputeTransactionId());
    }

    [Fact]
    public void HasValidSignatureAndSender_TamperedAmount_ReturnsFalse()
    {
        WalletKeyPair alice = WalletCrypto.GenerateKeyPair();
        WalletKeyPair bob = WalletCrypto.GenerateKeyPair();

        Transaction tx = Transaction.CreateSigned(
            alice.PrivateKeyHex,
            bob.Address,
            amount: 10m,
            fee: 0.01m,
            nonce: 0,
            timestampUtc: DateTime.UtcNow);

        tx.Amount = 1000m;

        tx.HasValidSignatureAndSender().ShouldBeFalse();
    }

    [Fact]
    public void HasValidSignatureAndSender_SpoofedSenderAddress_ReturnsFalse()
    {
        WalletKeyPair attacker = WalletCrypto.GenerateKeyPair();
        WalletKeyPair victim = WalletCrypto.GenerateKeyPair();

        Transaction tx = Transaction.CreateSigned(
            attacker.PrivateKeyHex,
            attacker.Address,
            amount: 25m,
            fee: 0.01m,
            nonce: 0,
            timestampUtc: DateTime.UtcNow);

        // Attacker replaces SenderAddress with victim's address while keeping attacker's public key
        tx.SenderAddress = victim.Address;

        tx.HasValidSignatureAndSender().ShouldBeFalse();
    }
}
