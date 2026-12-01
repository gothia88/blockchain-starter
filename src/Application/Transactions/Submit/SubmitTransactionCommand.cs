using FluentValidation;
using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Transactions.Submit;

public sealed record SubmitTransactionCommand(
    string SenderAddress,
    string SenderPublicKey,
    string RecipientAddress,
    decimal Amount,
    decimal Fee,
    long Nonce,
    DateTime TimestampUtc,
    string? Data,
    string Signature) : ICommand<Transaction>;

public sealed class SubmitTransactionCommandValidator : AbstractValidator<SubmitTransactionCommand>
{
    public SubmitTransactionCommandValidator()
    {
        RuleFor(c => c.SenderAddress).NotEmpty();
        RuleFor(c => c.SenderPublicKey).NotEmpty();
        RuleFor(c => c.RecipientAddress)
            .NotEmpty()
            .Must(addr => addr.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && addr.Length == 42)
            .WithMessage("Recipient address must be a 42-character '0x' hex address.");
        RuleFor(c => c.Amount).GreaterThan(0m);
        RuleFor(c => c.Fee).GreaterThanOrEqualTo(0m);
        RuleFor(c => c.Nonce).GreaterThanOrEqualTo(0L);
        RuleFor(c => c.Signature).NotEmpty();
    }
}

internal sealed class SubmitTransactionCommandHandler(IBlockchainNode node)
    : ICommandHandler<SubmitTransactionCommand, Transaction>
{
    public async Task<Result<Transaction>> Handle(
        SubmitTransactionCommand command,
        CancellationToken cancellationToken)
    {
        var transaction = new Transaction
        {
            SenderAddress = command.SenderAddress,
            SenderPublicKey = command.SenderPublicKey,
            RecipientAddress = command.RecipientAddress,
            Amount = Math.Round(command.Amount, 8),
            Fee = Math.Round(command.Fee, 8),
            Nonce = command.Nonce,
            TimestampUtc = command.TimestampUtc,
            Data = command.Data,
            Signature = command.Signature,
        };

        transaction.Id = transaction.ComputeTransactionId();

        return await node.SubmitTransactionAsync(transaction, cancellationToken);
    }
}
