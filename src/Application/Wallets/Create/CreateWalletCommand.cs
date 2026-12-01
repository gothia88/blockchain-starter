using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Wallets.Create;

public sealed record CreateWalletCommand : ICommand<WalletResponse>;

public sealed record WalletResponse(
    string Address,
    string PublicKeyHex,
    string PrivateKeyHex);

internal sealed class CreateWalletCommandHandler : ICommandHandler<CreateWalletCommand, WalletResponse>
{
    public Task<Result<WalletResponse>> Handle(CreateWalletCommand command, CancellationToken cancellationToken)
    {
        WalletKeyPair keyPair = WalletCrypto.GenerateKeyPair();

        return Task.FromResult(Result.Success(new WalletResponse(
            keyPair.Address,
            keyPair.PublicKeyHex,
            keyPair.PrivateKeyHex)));
    }
}
