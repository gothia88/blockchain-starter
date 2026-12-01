using BlockchainStarter.Domain.Cryptography;
using Shouldly;
using Xunit;

namespace BlockchainStarter.UnitTests;

public class MerkleTreeTests
{
    [Fact]
    public void ComputeRoot_EmptyList_ReturnsZeroHash()
    {
        MerkleTree.ComputeRoot([]).ShouldBe(Hash256.Zero);
    }

    [Fact]
    public void BuildAndVerifyProof_OddNumberOfLeaves_VerifiesEveryLeaf()
    {
        List<string> leaves =
        [
            Hash256.Compute("tx-0"),
            Hash256.Compute("tx-1"),
            Hash256.Compute("tx-2"),
            Hash256.Compute("tx-3"),
            Hash256.Compute("tx-4"),
        ];

        string root = MerkleTree.ComputeRoot(leaves);

        foreach (string leaf in leaves)
        {
            MerkleProof? proof = MerkleTree.BuildProof(leaves, leaf);

            proof.ShouldNotBeNull();
            proof.RootHash.ShouldBe(root);
            MerkleTree.VerifyProof(proof).ShouldBeTrue();
        }
    }

    [Fact]
    public void VerifyProof_TamperedLeaf_ReturnsFalse()
    {
        List<string> leaves =
        [
            Hash256.Compute("tx-a"),
            Hash256.Compute("tx-b"),
            Hash256.Compute("tx-c"),
        ];

        MerkleProof proof = MerkleTree.BuildProof(leaves, leaves[1])!;
        MerkleProof tampered = proof with { LeafHash = Hash256.Compute("tx-tampered") };

        MerkleTree.VerifyProof(tampered).ShouldBeFalse();
    }
}
