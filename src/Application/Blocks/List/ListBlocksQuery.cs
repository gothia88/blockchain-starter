using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Blocks.List;

public sealed record ListBlocksQuery : IQuery<IReadOnlyList<Block>>;

internal sealed class ListBlocksQueryHandler(IBlockchainNode node)
    : IQueryHandler<ListBlocksQuery, IReadOnlyList<Block>>
{
    public async Task<Result<IReadOnlyList<Block>>> Handle(
        ListBlocksQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Block> blocks = await node.GetBlocksAsync(cancellationToken);
        return Result.Success(blocks);
    }
}
