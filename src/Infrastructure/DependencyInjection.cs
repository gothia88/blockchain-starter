using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Infrastructure.Blockchain;
using BlockchainStarter.Infrastructure.Database;
using BlockchainStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BlockchainStarter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<BlockchainDbContext>(options => options.UseSqlite(
            configuration.GetConnectionString("Database") ?? "Data Source=blockchain.db"));

        services.AddSingleton(_ => BlockchainNodeOptions.FromConfiguration(configuration));
        services.AddSingleton<MempoolState>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        services.AddScoped<IBlockchainNode, PersistentBlockchainNode>();

        services.AddHttpClient<IPeerClient, HttpPeerClient>()
            .AddStandardResilienceHandler();

        return services;
    }
}
