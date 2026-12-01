using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.Infrastructure.Database;
using BlockchainStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace BlockchainStarter.Infrastructure.Blockchain;

internal sealed class PersistentBlockchainNode(
    BlockchainDbContext dbContext,
    MempoolState mempool,
    BlockchainNodeOptions options,
    IDateTimeProvider dateTimeProvider) : IBlockchainNode
{
    public int DefaultDifficulty => options.DefaultDifficulty;

    public async Task<IReadOnlyList<Block>> GetBlocksAsync(CancellationToken cancellationToken = default)
    {
        await mempool.Gate.WaitAsync(cancellationToken);
        try
        {
            return await LoadChainCoreAsync(cancellationToken);
        }
        finally
        {
            mempool.Gate.Release();
        }
    }

    public async Task<Block?> GetBlockByIndexAsync(int index, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Block> blocks = await GetBlocksAsync(cancellationToken);
        return blocks.FirstOrDefault(b => b.Index == index);
    }

    public IReadOnlyList<Transaction> GetPendingTransactions() =>
        mempool.GetSnapshot();

    public async Task<Result<Transaction>> SubmitTransactionAsync(
        Transaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        string expectedId = transaction.ComputeTransactionId();
        if (!string.Equals(transaction.Id, expectedId, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidId(expectedId, transaction.Id));
        }

        if (transaction.IsCoinbase || !transaction.HasValidSignatureAndSender())
        {
            return Result.Failure<Transaction>(TransactionErrors.InvalidSignature());
        }

        await mempool.Gate.WaitAsync(cancellationToken);
        try
        {
            if (mempool.Contains(transaction.Id))
            {
                return Result.Failure<Transaction>(TransactionErrors.DuplicateInMempool(transaction.Id));
            }

            List<Block> blocks = await LoadChainCoreAsync(cancellationToken);

            bool alreadyOnChain = blocks
                .SelectMany(b => b.Transactions)
                .Any(tx => string.Equals(tx.Id, transaction.Id, StringComparison.OrdinalIgnoreCase));

            if (alreadyOnChain)
            {
                return Result.Failure<Transaction>(TransactionErrors.DuplicateInMempool(transaction.Id));
            }

            Result<IReadOnlyDictionary<string, AccountSnapshot>> stateResult =
                BlockchainValidator.ValidateChainAndBuildState(blocks);

            if (stateResult.IsFailure)
            {
                return Result.Failure<Transaction>(stateResult.Error);
            }

            AccountSnapshot confirmed = stateResult.Value.TryGetValue(transaction.SenderAddress, out AccountSnapshot? found)
                ? found
                : new AccountSnapshot(transaction.SenderAddress, 0m, 0L);

            IReadOnlyList<Transaction> pendingFromSender = [.. mempool.GetSnapshot()
                .Where(tx => string.Equals(tx.SenderAddress, transaction.SenderAddress, StringComparison.OrdinalIgnoreCase))
                .OrderBy(tx => tx.Nonce)];

            long expectedNonce = confirmed.NextNonce + pendingFromSender.Count;
            if (transaction.Nonce != expectedNonce)
            {
                return Result.Failure<Transaction>(TransactionErrors.InvalidNonce(expectedNonce, transaction.Nonce));
            }

            decimal pendingSpend = pendingFromSender.Sum(tx => tx.Amount + tx.Fee);
            decimal available = confirmed.Balance - pendingSpend;
            decimal required = transaction.Amount + transaction.Fee;

            if (available < required)
            {
                return Result.Failure<Transaction>(
                    TransactionErrors.InsufficientBalance(transaction.SenderAddress, available, required));
            }

            mempool.Add(transaction);
            return transaction;
        }
        finally
        {
            mempool.Gate.Release();
        }
    }

    public async Task<Result<Block>> MinePendingBlockAsync(
        string minerAddress,
        int? difficultyOverride = null,
        CancellationToken cancellationToken = default)
    {
        await mempool.Gate.WaitAsync(cancellationToken);
        try
        {
            List<Block> blocks = await LoadChainCoreAsync(cancellationToken);
            Block tip = blocks[^1];
            int nextIndex = tip.Index + 1;
            int difficulty = Math.Clamp(difficultyOverride ?? options.DefaultDifficulty, 1, 5);
            DateTime now = dateTimeProvider.UtcNow;

            List<Transaction> selectedPending = [.. mempool.GetSnapshot()
                .OrderBy(tx => tx.SenderAddress, StringComparer.OrdinalIgnoreCase)
                .ThenBy(tx => tx.Nonce)
                .Take(options.MaxTransactionsPerBlock)];

            decimal totalFees = selectedPending.Sum(tx => tx.Fee);
            Transaction coinbase = Transaction.CreateCoinbase(
                minerAddress,
                Block.BaseBlockReward + totalFees,
                nextIndex,
                now);

            var blockTransactions = new List<Transaction>(selectedPending.Count + 1)
            {
                coinbase,
            };

            blockTransactions.AddRange(selectedPending);

            for (int pos = 0; pos < blockTransactions.Count; pos++)
            {
                blockTransactions[pos].BlockIndex = nextIndex;
                blockTransactions[pos].PositionInBlock = pos;
            }

            var newBlock = new Block
            {
                Index = nextIndex,
                TimestampUtc = now,
                PreviousHash = tip.Hash,
                Difficulty = difficulty,
                MinerAddress = minerAddress,
                Transactions = blockTransactions,
            };

            newBlock.MerkleRoot = newBlock.ComputeMerkleRoot();
            ProofOfWork.Mine(newBlock, cancellationToken);

            List<Block> candidateChain = [.. blocks, newBlock];
            Result<IReadOnlyDictionary<string, AccountSnapshot>> verification =
                BlockchainValidator.ValidateChainAndBuildState(candidateChain);

            if (verification.IsFailure)
            {
                return Result.Failure<Block>(verification.Error);
            }

            dbContext.Blocks.Add(newBlock);
            await dbContext.SaveChangesAsync(cancellationToken);

            mempool.RemoveMined(selectedPending.Select(tx => tx.Id));

            return newBlock;
        }
        finally
        {
            mempool.Gate.Release();
        }
    }

    public async Task<Result<bool>> TryReplaceChainAsync(
        IReadOnlyList<Block> candidateChain,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(candidateChain);

        Result<IReadOnlyDictionary<string, AccountSnapshot>> validation =
            BlockchainValidator.ValidateChainAndBuildState(candidateChain);

        if (validation.IsFailure)
        {
            return Result.Failure<bool>(validation.Error);
        }

        await mempool.Gate.WaitAsync(cancellationToken);
        try
        {
            List<Block> currentChain = await LoadChainCoreAsync(cancellationToken);

            double currentWork = ProofOfWork.ComputeCumulativeWork(currentChain);
            double candidateWork = ProofOfWork.ComputeCumulativeWork(candidateChain);

            if (candidateWork <= currentWork)
            {
                return false;
            }

            List<Block> existing = await dbContext.Blocks
                .Include(b => b.Transactions)
                .ToListAsync(cancellationToken);

            dbContext.Blocks.RemoveRange(existing);
            await dbContext.SaveChangesAsync(cancellationToken);

            foreach (Block candidateBlock in candidateChain)
            {
                for (int pos = 0; pos < candidateBlock.Transactions.Count; pos++)
                {
                    candidateBlock.Transactions[pos].BlockIndex = candidateBlock.Index;
                    candidateBlock.Transactions[pos].PositionInBlock = pos;
                }

                dbContext.Blocks.Add(candidateBlock);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            mempool.Clear();

            return true;
        }
        finally
        {
            mempool.Gate.Release();
        }
    }

    public IReadOnlyCollection<string> GetPeers() => mempool.GetPeers();

    public bool RegisterPeer(string peerBaseUrl) => mempool.RegisterPeer(peerBaseUrl);

    private async Task<List<Block>> LoadChainCoreAsync(CancellationToken cancellationToken)
    {
        List<Block> blocks = await dbContext.Blocks
            .AsNoTracking()
            .Include(b => b.Transactions)
            .OrderBy(b => b.Index)
            .ToListAsync(cancellationToken);

        foreach (Block block in blocks)
        {
            block.Transactions.Sort((a, b) => a.PositionInBlock.CompareTo(b.PositionInBlock));
        }

        if (blocks.Count > 0)
        {
            return blocks;
        }

        Block genesis = Block.CreateGenesis(options.GenesisAddress);
        genesis.Transactions[0].BlockIndex = 0;
        genesis.Transactions[0].PositionInBlock = 0;

        dbContext.Blocks.Add(genesis);
        await dbContext.SaveChangesAsync(cancellationToken);

        return [genesis];
    }
}
