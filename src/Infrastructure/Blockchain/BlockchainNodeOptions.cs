using Microsoft.Extensions.Configuration;

namespace BlockchainStarter.Infrastructure.Blockchain;

public sealed class BlockchainNodeOptions
{
    public string GenesisAddress { get; init; } = "0x0000000000000000000000000000000000000001";

    public int DefaultDifficulty { get; init; } = 3;

    public int MaxTransactionsPerBlock { get; init; } = 100;

    public static BlockchainNodeOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return new BlockchainNodeOptions
        {
            GenesisAddress = configuration["Blockchain:GenesisAddress"]
                ?? "0x0000000000000000000000000000000000000001",
            DefaultDifficulty = int.TryParse(configuration["Blockchain:DefaultDifficulty"], out int diff)
                ? Math.Clamp(diff, 1, 5)
                : 3,
            MaxTransactionsPerBlock = int.TryParse(configuration["Blockchain:MaxTransactionsPerBlock"], out int maxTx)
                ? Math.Clamp(maxTx, 1, 1000)
                : 100,
        };
    }
}
