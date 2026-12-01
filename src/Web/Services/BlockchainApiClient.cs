using System.Net.Http.Json;
using System.Text.Json;

namespace BlockchainStarter.Web.Services;

public sealed class BlockchainApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<BlockDto>> GetBlocksAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<BlockDto>>("api/blocks", SerializerOptions, cancellationToken) ?? [];

    public async Task<IReadOnlyList<TransactionDto>> GetPendingTransactionsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<TransactionDto>>("api/transactions/pending", SerializerOptions, cancellationToken) ?? [];

    public async Task<ChainVerificationDto?> VerifyChainAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<ChainVerificationDto>("api/chain/verify", SerializerOptions, cancellationToken);

    public async Task<MerkleProofDto?> GetMerkleProofAsync(string transactionId, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<MerkleProofDto>($"api/transactions/{transactionId}/merkle-proof", SerializerOptions, cancellationToken);

    public async Task<WalletDto> CreateWalletAsync(CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PostAsync("api/wallets", content: null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<WalletDto>(SerializerOptions, cancellationToken))!;
    }

    public async Task<AccountOverviewDto?> GetAccountAsync(string address, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<AccountOverviewDto>($"api/accounts/{address}", SerializerOptions, cancellationToken);

    public async Task<BlockDto> MineBlockAsync(string minerAddress, int difficulty = 2, CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PostAsJsonAsync(
            "api/blocks/mine",
            new MineBlockRequestDto(minerAddress, difficulty),
            SerializerOptions,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<BlockDto>(SerializerOptions, cancellationToken))!;
    }

    public async Task<TransactionDto> SignAndSubmitAsync(
        SignTransactionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        HttpResponseMessage response = await httpClient.PostAsJsonAsync(
            "api/wallets/sign",
            request,
            SerializerOptions,
            cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
        return (await response.Content.ReadFromJsonAsync<TransactionDto>(SerializerOptions, cancellationToken))!;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string body = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new InvalidOperationException(string.IsNullOrWhiteSpace(body) ? response.ReasonPhrase : body);
    }
}
