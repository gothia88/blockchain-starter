using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Blocks.VerifyChain;

public sealed record ChainVerificationResponse(
    bool IsValid,
    int BlockHeight,
    double CumulativeWork,
    string TipHash,
    int AccountCount,
    string? FailureCode = null,
    string? FailureDescription = null);

public sealed record VerifyChainQuery : IQuery<ChainVerificationResponse>;

internal sealed class VerifyChainQueryHandler(IBlockchainNode node)
    : IQueryHandler<VerifyChainQuery, ChainVerificationResponse>
{
    public async Task<Result<ChainVerificationResponse>> Handle(
        VerifyChainQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Block> blocks = await node.GetBlocksAsync(cancellationToken);

        Result<IReadOnlyDictionary<string, AccountSnapshot>> validation =
            BlockchainValidator.ValidateChainAndBuildState(blocks);

        double work = ProofOfWork.ComputeCumulativeWork(blocks);
        string tipHash = blocks.Count > 0 ? blocks[^1].Hash : string.Empty;

        if (validation.IsFailure)
        {
            return new ChainVerificationResponse(
                IsValid: false,
                BlockHeight: blocks.Count,
                CumulativeWork: work,
                TipHash: tipHash,
                AccountCount: 0,
                FailureCode: validation.Error.Code,
                FailureDescription: validation.Error.Description);
        }

        return new ChainVerificationResponse(
            IsValid: true,
            BlockHeight: blocks.Count,
            CumulativeWork: work,
            TipHash: tipHash,
            AccountCount: validation.Value.Count);
    }
}
