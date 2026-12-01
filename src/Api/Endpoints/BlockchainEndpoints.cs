using BlockchainStarter.Api.Infrastructure;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Application.Accounts.GetAccount;
using BlockchainStarter.Application.Blocks.GetByIndex;
using BlockchainStarter.Application.Blocks.GetMerkleProof;
using BlockchainStarter.Application.Blocks.List;
using BlockchainStarter.Application.Blocks.Mine;
using BlockchainStarter.Application.Blocks.VerifyChain;
using BlockchainStarter.Application.Peers;
using BlockchainStarter.Application.Transactions.ListPending;
using BlockchainStarter.Application.Transactions.Submit;
using BlockchainStarter.Application.Wallets.Create;
using BlockchainStarter.Application.Wallets.Sign;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Api.Endpoints;

public static class BlockchainEndpoints
{
    public static IEndpointRouteBuilder MapBlockchainEndpoints(this IEndpointRouteBuilder app)
    {
        // Wallets
        RouteGroupBuilder wallets = app.MapGroup("/api/wallets").WithTags("Wallets");

        wallets.MapPost("/", async (
            ICommandHandler<CreateWalletCommand, WalletResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<WalletResponse> result = await handler.Handle(new CreateWalletCommand(), cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("CreateWallet")
        .WithSummary("Generate a new ECDSA (NIST P-256) keypair and 0x address.");

        wallets.MapPost("/sign", async (
            SignAndSubmitTransactionCommand command,
            ICommandHandler<SignAndSubmitTransactionCommand, Transaction> handler,
            CancellationToken cancellationToken) =>
        {
            Result<Transaction> result = await handler.Handle(command, cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("SignAndSubmitTransaction")
        .WithSummary("Sign a transaction with a PKCS#8 private key and optionally submit to the mempool.");

        // Accounts
        app.MapGet("/api/accounts/{address}", async (
            string address,
            IQueryHandler<GetAccountQuery, AccountOverviewResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<AccountOverviewResponse> result = await handler.Handle(new GetAccountQuery(address), cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags("Accounts")
        .WithName("GetAccount");

        // Transactions & Mempool
        RouteGroupBuilder transactions = app.MapGroup("/api/transactions").WithTags("Transactions");

        transactions.MapGet("/pending", async (
            IQueryHandler<ListPendingTransactionsQuery, IReadOnlyList<Transaction>> handler,
            CancellationToken cancellationToken) =>
        {
            Result<IReadOnlyList<Transaction>> result = await handler.Handle(
                new ListPendingTransactionsQuery(),
                cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("ListPendingTransactions");

        transactions.MapPost("/", async (
            SubmitTransactionCommand command,
            ICommandHandler<SubmitTransactionCommand, Transaction> handler,
            CancellationToken cancellationToken) =>
        {
            Result<Transaction> result = await handler.Handle(command, cancellationToken);
            return result.Match(
                tx => Results.Created($"/api/transactions/{tx.Id}/merkle-proof", tx),
                CustomResults.Problem);
        })
        .WithName("SubmitTransaction")
        .WithSummary("Validate and submit a pre-signed transaction to the mempool.");

        transactions.MapGet("/{transactionId}/merkle-proof", async (
            string transactionId,
            IQueryHandler<GetMerkleProofQuery, MerkleProofResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<MerkleProofResponse> result = await handler.Handle(
                new GetMerkleProofQuery(transactionId),
                cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("GetMerkleProof")
        .WithSummary("Build and verify an SPV Merkle inclusion proof for a confirmed transaction.");

        // Blocks & Chain
        RouteGroupBuilder blocks = app.MapGroup("/api/blocks").WithTags("Blocks");

        blocks.MapGet("/", async (
            IQueryHandler<ListBlocksQuery, IReadOnlyList<Block>> handler,
            CancellationToken cancellationToken) =>
        {
            Result<IReadOnlyList<Block>> result = await handler.Handle(new ListBlocksQuery(), cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("ListBlocks");

        blocks.MapGet("/{index:int}", async (
            int index,
            IQueryHandler<GetBlockByIndexQuery, Block> handler,
            CancellationToken cancellationToken) =>
        {
            Result<Block> result = await handler.Handle(new GetBlockByIndexQuery(index), cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("GetBlockByIndex");

        blocks.MapPost("/mine", async (
            MineBlockCommand command,
            ICommandHandler<MineBlockCommand, Block> handler,
            CancellationToken cancellationToken) =>
        {
            Result<Block> result = await handler.Handle(command, cancellationToken);
            return result.Match(
                block => Results.Created($"/api/blocks/{block.Index}", block),
                CustomResults.Problem);
        })
        .WithName("MineBlock")
        .WithSummary("Mine a Proof-of-Work block with pending mempool transactions and a coinbase reward.");

        app.MapGet("/api/chain/verify", async (
            IQueryHandler<VerifyChainQuery, ChainVerificationResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<ChainVerificationResponse> result = await handler.Handle(new VerifyChainQuery(), cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithTags("Chain")
        .WithName("VerifyChain")
        .WithSummary("Validate headers, Merkle roots, Proof-of-Work, signatures, nonces and balances from Genesis.");

        // P2P Peers
        RouteGroupBuilder peers = app.MapGroup("/api/peers").WithTags("Peers");

        peers.MapPost("/", async (
            RegisterPeerCommand command,
            ICommandHandler<RegisterPeerCommand, IReadOnlyCollection<string>> handler,
            CancellationToken cancellationToken) =>
        {
            Result<IReadOnlyCollection<string>> result = await handler.Handle(command, cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("RegisterPeer");

        peers.MapPost("/sync", async (
            ICommandHandler<SyncPeersCommand, SyncPeersResponse> handler,
            CancellationToken cancellationToken) =>
        {
            Result<SyncPeersResponse> result = await handler.Handle(new SyncPeersCommand(), cancellationToken);
            return result.Match(Results.Ok, CustomResults.Problem);
        })
        .WithName("SyncPeers")
        .WithSummary("Fetch chains from registered peers and adopt the heaviest valid chain.");

        return app;
    }
}
