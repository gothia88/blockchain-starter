using System.Net.Http.Json;
using System.Text.Json;
using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Domain.Blocks;

namespace BlockchainStarter.Infrastructure.Blockchain;

internal sealed class HttpPeerClient(HttpClient httpClient) : IPeerClient
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<Block>?> FetchChainAsync(
        string peerBaseUrl,
        CancellationToken cancellationToken = default)
    {
        try
        {
            string url = $"{peerBaseUrl.TrimEnd('/')}/api/blocks";
            List<Block>? blocks = await httpClient.GetFromJsonAsync<List<Block>>(
                url,
                SerializerOptions,
                cancellationToken);

            return blocks;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
