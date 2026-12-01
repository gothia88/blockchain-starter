using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Domain.Blocks;

public sealed record AccountSnapshot(string Address, decimal Balance, long NextNonce);

/// <summary>
/// Deterministic full-chain and state-transition verifier.
/// Verifies header links, Merkle roots, Proof-of-Work, transaction signatures,
/// coinbase rewards, replay nonces, and non-negative balances from Genesis.
/// </summary>
public static class BlockchainValidator
{
    public static Result<IReadOnlyDictionary<string, AccountSnapshot>> ValidateChainAndBuildState(
        IReadOnlyList<Block> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);

        if (blocks.Count == 0)
        {
            return Result.Failure<IReadOnlyDictionary<string, AccountSnapshot>>(
                BlockchainErrors.EmptyChain());
        }

        var balances = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var nonces = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < blocks.Count; i++)
        {
            Block block = blocks[i];

            if (block.Index != i)
            {
                return Result.Failure<IReadOnlyDictionary<string, AccountSnapshot>>(
                    BlockchainErrors.InvalidBlockIndex(i, block.Index));
            }

            string expectedPreviousHash = i == 0 ? Hash256.Zero : blocks[i - 1].Hash;

            if (!string.Equals(block.PreviousHash, expectedPreviousHash, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<IReadOnlyDictionary<string, AccountSnapshot>>(
                    BlockchainErrors.BrokenPreviousHashLink(block.Index));
            }

            string expectedMerkleRoot = block.ComputeMerkleRoot();

            if (!string.Equals(block.MerkleRoot, expectedMerkleRoot, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure<IReadOnlyDictionary<string, AccountSnapshot>>(
                    BlockchainErrors.InvalidMerkleRoot(block.Index));
            }

            string expectedHash = block.ComputeHeaderHash(block.Nonce);

            if (!string.Equals(block.Hash, expectedHash, StringComparison.OrdinalIgnoreCase) ||
                !ProofOfWork.MeetsDifficulty(block.Hash, block.Difficulty))
            {
                return Result.Failure<IReadOnlyDictionary<string, AccountSnapshot>>(
                    BlockchainErrors.InvalidProofOfWork(block.Index));
            }

            Result stateResult = ApplyBlockTransactions(block, balances, nonces);

            if (stateResult.IsFailure)
            {
                return Result.Failure<IReadOnlyDictionary<string, AccountSnapshot>>(stateResult.Error);
            }
        }

        var snapshots = new Dictionary<string, AccountSnapshot>(StringComparer.OrdinalIgnoreCase);

        foreach ((string address, decimal balance) in balances)
        {
            long nextNonce = nonces.GetValueOrDefault(address, 0L);
            snapshots[address] = new AccountSnapshot(address, balance, nextNonce);
        }

        return snapshots;
    }

    private static Result ApplyBlockTransactions(
        Block block,
        Dictionary<string, decimal> balances,
        Dictionary<string, long> nonces)
    {
        if (block.Transactions.Count == 0)
        {
            return Result.Failure(BlockchainErrors.MissingCoinbase(block.Index));
        }

        decimal totalFees = block.Transactions.Where(tx => !tx.IsCoinbase).Sum(tx => tx.Fee);
        decimal expectedCoinbaseLimit = Block.BaseBlockReward + totalFees;
        int coinbaseCount = 0;

        foreach (Transaction tx in block.Transactions)
        {
            string recomputedId = tx.ComputeTransactionId();

            if (!string.Equals(tx.Id, recomputedId, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure(TransactionErrors.InvalidId(recomputedId, tx.Id));
            }

            if (!tx.HasValidSignatureAndSender())
            {
                return Result.Failure(TransactionErrors.InvalidSignature());
            }

            if (tx.IsCoinbase)
            {
                coinbaseCount++;

                if (coinbaseCount > 1 || tx.Amount > expectedCoinbaseLimit)
                {
                    return Result.Failure(BlockchainErrors.InvalidCoinbaseReward(block.Index));
                }

                balances[tx.RecipientAddress] = balances.GetValueOrDefault(tx.RecipientAddress, 0m) + tx.Amount;
                continue;
            }

            long expectedNonce = nonces.GetValueOrDefault(tx.SenderAddress, 0L);

            if (tx.Nonce != expectedNonce)
            {
                return Result.Failure(TransactionErrors.InvalidNonce(expectedNonce, tx.Nonce));
            }

            decimal senderBalance = balances.GetValueOrDefault(tx.SenderAddress, 0m);
            decimal totalSpend = tx.Amount + tx.Fee;

            if (senderBalance < totalSpend)
            {
                return Result.Failure(TransactionErrors.InsufficientBalance(tx.SenderAddress, senderBalance, totalSpend));
            }

            balances[tx.SenderAddress] = senderBalance - totalSpend;
            nonces[tx.SenderAddress] = expectedNonce + 1;
            balances[tx.RecipientAddress] = balances.GetValueOrDefault(tx.RecipientAddress, 0m) + tx.Amount;
        }

        return coinbaseCount == 1
            ? Result.Success()
            : Result.Failure(BlockchainErrors.MissingCoinbase(block.Index));
    }
}
