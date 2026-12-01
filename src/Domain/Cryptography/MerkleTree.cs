namespace BlockchainStarter.Domain.Cryptography;

public sealed record MerkleProofStep(string SiblingHash, bool IsLeftSibling);

public sealed record MerkleProof(
    string LeafHash,
    string RootHash,
    IReadOnlyList<MerkleProofStep> Steps);

/// <summary>
/// Binary Merkle tree over transaction hashes, with SPV-style inclusion proof
/// generation and verification.
/// </summary>
public static class MerkleTree
{
    public static string ComputeRoot(IReadOnlyList<string> leafHashes)
    {
        ArgumentNullException.ThrowIfNull(leafHashes);

        if (leafHashes.Count == 0)
        {
            return Hash256.Zero;
        }

        List<string> currentLevel = [.. leafHashes];

        while (currentLevel.Count > 1)
        {
            if (currentLevel.Count % 2 != 0)
            {
                currentLevel.Add(currentLevel[^1]);
            }

            var nextLevel = new List<string>(currentLevel.Count / 2);

            for (int i = 0; i < currentLevel.Count; i += 2)
            {
                nextLevel.Add(Hash256.Combine(currentLevel[i], currentLevel[i + 1]));
            }

            currentLevel = nextLevel;
        }

        return currentLevel[0];
    }

    public static MerkleProof? BuildProof(IReadOnlyList<string> leafHashes, string targetLeafHash)
    {
        ArgumentNullException.ThrowIfNull(leafHashes);
        ArgumentNullException.ThrowIfNull(targetLeafHash);

        int index = -1;
        for (int i = 0; i < leafHashes.Count; i++)
        {
            if (string.Equals(leafHashes[i], targetLeafHash, StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return null;
        }

        List<string> currentLevel = [.. leafHashes];
        var steps = new List<MerkleProofStep>();

        while (currentLevel.Count > 1)
        {
            if (currentLevel.Count % 2 != 0)
            {
                currentLevel.Add(currentLevel[^1]);
            }

            bool isRightNode = index % 2 == 1;
            int siblingIndex = isRightNode ? index - 1 : index + 1;

            steps.Add(new MerkleProofStep(
                SiblingHash: currentLevel[siblingIndex],
                IsLeftSibling: isRightNode));

            var nextLevel = new List<string>(currentLevel.Count / 2);

            for (int i = 0; i < currentLevel.Count; i += 2)
            {
                nextLevel.Add(Hash256.Combine(currentLevel[i], currentLevel[i + 1]));
            }

            currentLevel = nextLevel;
            index /= 2;
        }

        return new MerkleProof(targetLeafHash, currentLevel[0], steps);
    }

    public static bool VerifyProof(MerkleProof proof)
    {
        ArgumentNullException.ThrowIfNull(proof);

        string current = proof.LeafHash;

        foreach (MerkleProofStep step in proof.Steps)
        {
            current = step.IsLeftSibling
                ? Hash256.Combine(step.SiblingHash, current)
                : Hash256.Combine(current, step.SiblingHash);
        }

        return string.Equals(current, proof.RootHash, StringComparison.OrdinalIgnoreCase);
    }
}
