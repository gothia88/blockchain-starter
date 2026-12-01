using System.Net;
using System.Net.Http.Json;
using BlockchainStarter.Application.Accounts.GetAccount;
using BlockchainStarter.Application.Blocks.GetMerkleProof;
using BlockchainStarter.Application.Blocks.VerifyChain;
using BlockchainStarter.Application.Wallets.Create;
using BlockchainStarter.Application.Wallets.Sign;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Transactions;
using Shouldly;
using Xunit;

namespace BlockchainStarter.IntegrationTests;

public class BlockchainNodeFlowTests : IClassFixture<BlockchainApiFactory>
{
    private readonly HttpClient _client;

    public BlockchainNodeFlowTests(BlockchainApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        HttpResponseMessage response = await _client.GetAsync("/health");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task FullLifecycle_CreateWallets_Mine_SignTransfer_VerifyBalancesAndMerkleProof()
    {
        // 1. Create Alice, Bob and Miner wallets
        WalletResponse alice = (await (await _client.PostAsync("/api/wallets", null))
            .Content.ReadFromJsonAsync<WalletResponse>())!;
        WalletResponse bob = (await (await _client.PostAsync("/api/wallets", null))
            .Content.ReadFromJsonAsync<WalletResponse>())!;
        WalletResponse miner = (await (await _client.PostAsync("/api/wallets", null))
            .Content.ReadFromJsonAsync<WalletResponse>())!;

        // 2. Mine Block #1 to fund Alice (+50 coins)
        HttpResponseMessage mine1 = await _client.PostAsJsonAsync("/api/blocks/mine", new
        {
            minerAddress = alice.Address,
            difficulty = 2,
        });
        mine1.StatusCode.ShouldBe(HttpStatusCode.Created);

        AccountOverviewResponse aliceBefore = (await _client
            .GetFromJsonAsync<AccountOverviewResponse>($"/api/accounts/{alice.Address}"))!;
        aliceBefore.ConfirmedBalance.ShouldBe(50m);
        aliceBefore.NextAvailableNonce.ShouldBe(0L);

        // 3. Alice signs & submits a 15 COIN transfer (0.25 fee) to Bob
        HttpResponseMessage signResp = await _client.PostAsJsonAsync(
            "/api/wallets/sign",
            new SignAndSubmitTransactionCommand(
                alice.PrivateKeyHex,
                bob.Address,
                Amount: 15m,
                Fee: 0.25m,
                Nonce: null,
                Data: "Invoice #42"));
        signResp.StatusCode.ShouldBe(HttpStatusCode.OK);

        Transaction submittedTx = (await signResp.Content.ReadFromJsonAsync<Transaction>())!;
        submittedTx.Nonce.ShouldBe(0L);

        // 4. Attempting to overspend remaining available balance (34.75) is rejected
        HttpResponseMessage overspendResp = await _client.PostAsJsonAsync(
            "/api/wallets/sign",
            new SignAndSubmitTransactionCommand(
                alice.PrivateKeyHex,
                bob.Address,
                Amount: 40m,
                Fee: 0.1m));
        overspendResp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        // 5. Mine Block #2 to confirm Alice -> Bob transfer; miner collects 50 + 0.25 fee
        HttpResponseMessage mine2 = await _client.PostAsJsonAsync("/api/blocks/mine", new
        {
            minerAddress = miner.Address,
            difficulty = 2,
        });
        mine2.StatusCode.ShouldBe(HttpStatusCode.Created);
        Block minedBlock2 = (await mine2.Content.ReadFromJsonAsync<Block>())!;
        minedBlock2.Transactions.Count.ShouldBe(2);

        // 6. Verify balances
        AccountOverviewResponse aliceAfter = (await _client
            .GetFromJsonAsync<AccountOverviewResponse>($"/api/accounts/{alice.Address}"))!;
        AccountOverviewResponse bobAfter = (await _client
            .GetFromJsonAsync<AccountOverviewResponse>($"/api/accounts/{bob.Address}"))!;
        AccountOverviewResponse minerAfter = (await _client
            .GetFromJsonAsync<AccountOverviewResponse>($"/api/accounts/{miner.Address}"))!;

        aliceAfter.ConfirmedBalance.ShouldBe(34.75m);
        aliceAfter.ConfirmedNextNonce.ShouldBe(1L);
        bobAfter.ConfirmedBalance.ShouldBe(15m);
        minerAfter.ConfirmedBalance.ShouldBe(50.25m);

        // 7. Verify SPV Merkle inclusion proof for Alice's transaction
        MerkleProofResponse proof = (await _client
            .GetFromJsonAsync<MerkleProofResponse>($"/api/transactions/{submittedTx.Id}/merkle-proof"))!;
        proof.IsVerified.ShouldBeTrue();
        proof.BlockIndex.ShouldBe(minedBlock2.Index);
        proof.MerkleRoot.ShouldBe(minedBlock2.MerkleRoot);

        // 8. Verify full chain integrity from Genesis
        ChainVerificationResponse verification = (await _client
            .GetFromJsonAsync<ChainVerificationResponse>("/api/chain/verify"))!;
        verification.IsValid.ShouldBeTrue();
        verification.BlockHeight.ShouldBeGreaterThanOrEqualTo(3);
    }
}
