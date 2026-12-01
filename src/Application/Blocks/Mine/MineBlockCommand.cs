using FluentValidation;
using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Blocks.Mine;

public sealed record MineBlockCommand(string MinerAddress, int? Difficulty = null) : ICommand<Block>;

public sealed class MineBlockCommandValidator : AbstractValidator<MineBlockCommand>
{
    public MineBlockCommandValidator()
    {
        RuleFor(c => c.MinerAddress)
            .NotEmpty()
            .Must(addr => addr.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && addr.Length == 42)
            .WithMessage("Miner address must be a 42-character '0x' hex address.");

        RuleFor(c => c.Difficulty)
            .InclusiveBetween(1, 5)
            .When(c => c.Difficulty.HasValue);
    }
}

internal sealed class MineBlockCommandHandler(IBlockchainNode node)
    : ICommandHandler<MineBlockCommand, Block>
{
    public Task<Result<Block>> Handle(MineBlockCommand command, CancellationToken cancellationToken) =>
        node.MinePendingBlockAsync(command.MinerAddress, command.Difficulty, cancellationToken);
}
