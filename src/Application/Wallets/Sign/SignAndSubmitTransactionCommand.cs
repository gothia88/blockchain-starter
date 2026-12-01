using FluentValidation;
using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Wallets.Sign;

/// <summary>
/// Signs a transaction with a PKCS#8 private key and optionally submits it to the
/// mempool in one step. If <see cref="Nonce"/> is null, the next valid nonce for
/// the sender (confirmed + pending in mempool) is resolved automatically.
/// </summary>
public sealed record SignAndSubmitTransactionCommand(
    string PrivateKeyHex,
    string RecipientAddress,
    decimal Amount,
    decimal Fee = 0.01m,
    long? Nonce = null,
    string? Data = null,
    bool SubmitToMempool = true) : ICommand<Transaction>;

public sealed class SignAndSubmitTransactionCommandValidator : AbstractValidator<SignAndSubmitTransactionCommand>
{
    public SignAndSubmitTransactionCommandValidator()
    {
        RuleFor(c => c.PrivateKeyHex).NotEmpty();
        RuleFor(c => c.RecipientAddress)
            .NotEmpty()
            .Must(addr => addr.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && addr.Length == 42)
            .WithMessage("Recipient address must be a 42-character '0x' hex address.");
        RuleFor(c => c.Amount).GreaterThan(0m);
        RuleFor(c => c.Fee).GreaterThanOrEqualTo(0m);
        RuleFor(c => c.Data).MaximumLength(512);
    }
}

internal sealed class SignAndSubmitTransactionCommandHandler(
    IBlockchainNode node,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<SignAndSubmitTransactionCommand, Transaction>
{
    public async Task<Result<Transaction>> Handle(
        SignAndSubmitTransactionCommand command,
        CancellationToken cancellationToken)
    {
        string senderAddress;
        try
        {
            string pubKey = WalletCrypto.GetPublicKeyFromPrivateKey(command.PrivateKeyHex);
            senderAddress = WalletCrypto.DeriveAddressFromPublicKeyHex(pubKey);
        }
        catch (Exception)
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidPrivateKey());
        }

        long nonce = command.Nonce ?? await ResolveNextNonceAsync(senderAddress, cancellationToken);

        Transaction signed = Transaction.CreateSigned(
            command.PrivateKeyHex,
            command.RecipientAddress,
            command.Amount,
            command.Fee,
            nonce,
            dateTimeProvider.UtcNow,
            command.Data);

        if (!command.SubmitToMempool)
        {
            return signed;
        }

        return await node.SubmitTransactionAsync(signed, cancellationToken);
    }

    private async Task<long> ResolveNextNonceAsync(string senderAddress, CancellationToken cancellationToken)
    {
        IReadOnlyList<Block> blocks = await node.GetBlocksAsync(cancellationToken);
        Result<IReadOnlyDictionary<string, AccountSnapshot>> state =
            BlockchainValidator.ValidateChainAndBuildState(blocks);

        long confirmedNextNonce = state.IsSuccess && state.Value.TryGetValue(senderAddress, out AccountSnapshot? snapshot)
            ? snapshot.NextNonce
            : 0L;

        int pendingCount = node.GetPendingTransactions()
            .Count(tx => string.Equals(tx.SenderAddress, senderAddress, StringComparison.OrdinalIgnoreCase));

        return confirmedNextNonce + pendingCount;
    }
}
