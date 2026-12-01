using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Blocks.GetMerkleProof;

public sealed record MerkleProofResponse(
    int BlockIndex,
    string BlockHash,
    string TransactionId,
    string MerkleRoot,
    bool IsVerified,
    IReadOnlyList<MerkleProofStep> Steps);

public sealed record GetMerkleProofQuery(string TransactionId) : IQuery<MerkleProofResponse>;

internal sealed class GetMerkleProofQueryHandler(IBlockchainNode node)
    : IQueryHandler<GetMerkleProofQuery, MerkleProofResponse>
{
    public async Task<Result<MerkleProofResponse>> Handle(
        GetMerkleProofQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Block> blocks = await node.GetBlocksAsync(cancellationToken);

        foreach (Block block in blocks)
        {
            Transaction? match = block.Transactions.FirstOrDefault(
                tx => string.Equals(tx.Id, query.TransactionId, StringComparison.OrdinalIgnoreCase));

            if (match is null)
            {
                continue;
            }

            List<string> leafHashes = [.. block.Transactions.Select(tx => tx.Id)];
            MerkleProof? proof = MerkleTree.BuildProof(leafHashes, match.Id);

            if (proof is null)
            {
                break;
            }

            bool verified = MerkleTree.VerifyProof(proof) &&
                            string.Equals(proof.RootHash, block.MerkleRoot, StringComparison.OrdinalIgnoreCase);

            return new MerkleProofResponse(
                block.Index,
                block.Hash,
                match.Id,
                block.MerkleRoot,
                verified,
                proof.Steps);
        }

        return Result.Failure<MerkleProofResponse>(BlockchainErrors.TransactionNotFound(query.TransactionId));
    }
}
