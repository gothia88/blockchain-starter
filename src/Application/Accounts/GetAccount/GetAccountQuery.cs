using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Accounts.GetAccount;

public sealed record AccountOverviewResponse(
    string Address,
    decimal ConfirmedBalance,
    decimal PendingOutgoingAmount,
    decimal AvailableBalance,
    long ConfirmedNextNonce,
    long NextAvailableNonce,
    IReadOnlyList<Transaction> ConfirmedTransactions,
    IReadOnlyList<Transaction> PendingTransactions);

public sealed record GetAccountQuery(string Address) : IQuery<AccountOverviewResponse>;

internal sealed class GetAccountQueryHandler(IBlockchainNode node)
    : IQueryHandler<GetAccountQuery, AccountOverviewResponse>
{
    public async Task<Result<AccountOverviewResponse>> Handle(
        GetAccountQuery query,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Block> blocks = await node.GetBlocksAsync(cancellationToken);
        Result<IReadOnlyDictionary<string, AccountSnapshot>> stateResult =
            BlockchainValidator.ValidateChainAndBuildState(blocks);

        if (stateResult.IsFailure)
        {
            return Result.Failure<AccountOverviewResponse>(stateResult.Error);
        }

        AccountSnapshot snapshot = stateResult.Value.TryGetValue(query.Address, out AccountSnapshot? found)
            ? found
            : new AccountSnapshot(query.Address, 0m, 0L);

        IReadOnlyList<Transaction> pendingAll = node.GetPendingTransactions();

        List<Transaction> pendingForAddress = [.. pendingAll.Where(tx =>
            string.Equals(tx.SenderAddress, query.Address, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(tx.RecipientAddress, query.Address, StringComparison.OrdinalIgnoreCase))];

        decimal pendingOutgoing = pendingAll
            .Where(tx => string.Equals(tx.SenderAddress, query.Address, StringComparison.OrdinalIgnoreCase))
            .Sum(tx => tx.Amount + tx.Fee);

        int pendingSentCount = pendingAll
            .Count(tx => string.Equals(tx.SenderAddress, query.Address, StringComparison.OrdinalIgnoreCase));

        List<Transaction> confirmedForAddress = [.. blocks
            .SelectMany(b => b.Transactions)
            .Where(tx =>
                string.Equals(tx.SenderAddress, query.Address, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(tx.RecipientAddress, query.Address, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(tx => tx.TimestampUtc)];

        decimal available = Math.Max(0m, snapshot.Balance - pendingOutgoing);

        return new AccountOverviewResponse(
            query.Address,
            snapshot.Balance,
            pendingOutgoing,
            available,
            snapshot.NextNonce,
            snapshot.NextNonce + pendingSentCount,
            confirmedForAddress,
            pendingForAddress);
    }
}
