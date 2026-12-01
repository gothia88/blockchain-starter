namespace BlockchainStarter.Domain.Blocks;

/// <summary>
/// Proof-of-Work engine. A block hash is valid when it begins with
/// <see cref="Block.Difficulty"/> leading hexadecimal zeroes.
/// </summary>
public static class ProofOfWork
{
    public static bool MeetsDifficulty(string blockHash, int difficulty)
    {
        if (string.IsNullOrEmpty(blockHash) || difficulty < 0 || difficulty > blockHash.Length)
        {
            return false;
        }

        for (int i = 0; i < difficulty; i++)
        {
            if (blockHash[i] != '0')
            {
                return false;
            }
        }

        return true;
    }

    public static void Mine(Block block, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(block);

        long nonce = 0;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string candidateHash = block.ComputeHeaderHash(nonce);

            if (MeetsDifficulty(candidateHash, block.Difficulty))
            {
                block.Nonce = nonce;
                block.Hash = candidateHash;
                return;
            }

            nonce++;
        }
    }

    /// <summary>
    /// Cumulative work of a chain, where each block contributes 16^Difficulty.
    /// Used by the consensus rule to select the heaviest valid chain.
    /// </summary>
    public static double ComputeCumulativeWork(IEnumerable<Block> chain) =>
        chain.Sum(block => Math.Pow(16, block.Difficulty));
}
