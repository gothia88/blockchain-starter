using FluentValidation;
using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Peers;

public sealed record RegisterPeerCommand(string PeerUrl) : ICommand<IReadOnlyCollection<string>>;

public sealed class RegisterPeerCommandValidator : AbstractValidator<RegisterPeerCommand>
{
    public RegisterPeerCommandValidator()
    {
        RuleFor(c => c.PeerUrl)
            .NotEmpty()
            .Must(url => Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
                         (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .WithMessage("PeerUrl must be an absolute HTTP or HTTPS URL.");
    }
}

internal sealed class RegisterPeerCommandHandler(IBlockchainNode node)
    : ICommandHandler<RegisterPeerCommand, IReadOnlyCollection<string>>
{
    public Task<Result<IReadOnlyCollection<string>>> Handle(
        RegisterPeerCommand command,
        CancellationToken cancellationToken)
    {
        node.RegisterPeer(command.PeerUrl.TrimEnd('/'));
        return Task.FromResult(Result.Success(node.GetPeers()));
    }
}

public sealed record SyncPeersResponse(
    bool ChainReplaced,
    int CurrentHeight,
    string WinningTipHash,
    int PeersContacted);

public sealed record SyncPeersCommand : ICommand<SyncPeersResponse>;

internal sealed class SyncPeersCommandHandler(
    IBlockchainNode node,
    IPeerClient peerClient) : ICommandHandler<SyncPeersCommand, SyncPeersResponse>
{
    public async Task<Result<SyncPeersResponse>> Handle(
        SyncPeersCommand command,
        CancellationToken cancellationToken)
    {
        IReadOnlyCollection<string> peers = node.GetPeers();
        bool replacedAny = false;
        int contacted = 0;

        foreach (string peer in peers)
        {
            IReadOnlyList<Block>? candidate = await peerClient.FetchChainAsync(peer, cancellationToken);
            if (candidate is null || candidate.Count == 0)
            {
                continue;
            }

            contacted++;
            Result<bool> replaceResult = await node.TryReplaceChainAsync(candidate, cancellationToken);
            if (replaceResult.IsSuccess && replaceResult.Value)
            {
                replacedAny = true;
            }
        }

        IReadOnlyList<Block> current = await node.GetBlocksAsync(cancellationToken);

        return new SyncPeersResponse(
            replacedAny,
            current.Count,
            current.Count > 0 ? current[^1].Hash : string.Empty,
            contacted);
    }
}
