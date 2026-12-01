using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Blocks.GetByIndex;

public sealed record GetBlockByIndexQuery(int Index) : IQuery<Block>;

internal sealed class GetBlockByIndexQueryHandler(IBlockchainNode node)
    : IQueryHandler<GetBlockByIndexQuery, Block>
{
    public async Task<Result<Block>> Handle(
        GetBlockByIndexQuery query,
        CancellationToken cancellationToken)
    {
        Block? block = await node.GetBlockByIndexAsync(query.Index, cancellationToken);

        return block is not null
            ? Result.Success(block)
            : Result.Failure<Block>(BlockchainErrors.BlockNotFound(query.Index));
    }
}
