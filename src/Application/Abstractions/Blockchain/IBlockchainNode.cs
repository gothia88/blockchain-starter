using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Abstractions.Blockchain;

/// <summary>
/// Abstraction over the node's persistent block store, mempool, and peer registry.
/// </summary>
public interface IBlockchainNode
{
    int DefaultDifficulty { get; }

    Task<IReadOnlyList<Block>> GetBlocksAsync(CancellationToken cancellationToken = default);

    Task<Block?> GetBlockByIndexAsync(int index, CancellationToken cancellationToken = default);

    IReadOnlyList<Transaction> GetPendingTransactions();

    Task<Result<Transaction>> SubmitTransactionAsync(
        Transaction transaction,
        CancellationToken cancellationToken = default);

    Task<Result<Block>> MinePendingBlockAsync(
        string minerAddress,
        int? difficultyOverride = null,
        CancellationToken cancellationToken = default);

    Task<Result<bool>> TryReplaceChainAsync(
        IReadOnlyList<Block> candidateChain,
        CancellationToken cancellationToken = default);

    IReadOnlyCollection<string> GetPeers();

    bool RegisterPeer(string peerBaseUrl);
}

public interface IPeerClient
{
    Task<IReadOnlyList<Block>?> FetchChainAsync(
        string peerBaseUrl,
        CancellationToken cancellationToken = default);
}
