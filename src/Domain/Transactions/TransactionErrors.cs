using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Domain.Transactions;

public static class TransactionErrors
{
    public static Error InvalidSignature() =>
        Error.Validation(
            "Transactions.InvalidSignature",
            "The transaction signature is invalid or the public key does not match the sender address.");

    public static Error InvalidId(string expected, string actual) =>
        Error.Validation(
            "Transactions.InvalidId",
            $"Transaction hash mismatch. Expected '{expected}', got '{actual}'.");

    public static Error DuplicateInMempool(string txId) =>
        Error.Conflict(
            "Transactions.Duplicate",
            $"Transaction '{txId}' is already in the mempool or confirmed on-chain.");

    public static Error InvalidNonce(long expectedNonce, long actualNonce) =>
        Error.Validation(
            "Transactions.InvalidNonce",
            $"Invalid account nonce. Expected {expectedNonce}, got {actualNonce}.");

    public static Error InsufficientBalance(string address, decimal available, decimal required) =>
        Error.Validation(
            "Transactions.InsufficientBalance",
            $"Address '{address}' has {available:0.########} available, but the transaction requires {required:0.########} (amount + fee).");

    public static Error InvalidPrivateKey() =>
        Error.Validation(
            "Transactions.InvalidPrivateKey",
            "The provided PKCS#8 private key hex is invalid.");
}
