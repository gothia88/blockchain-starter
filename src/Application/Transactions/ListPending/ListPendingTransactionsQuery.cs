using BlockchainStarter.Application.Abstractions.Blockchain;
using BlockchainStarter.Application.Abstractions.Messaging;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Application.Transactions.ListPending;

public sealed record ListPendingTransactionsQuery : IQuery<IReadOnlyList<Transaction>>;

internal sealed class ListPendingTransactionsQueryHandler(IBlockchainNode node)
    : IQueryHandler<ListPendingTransactionsQuery, IReadOnlyList<Transaction>>
{
    public Task<Result<IReadOnlyList<Transaction>>> Handle(
        ListPendingTransactionsQuery query,
        CancellationToken cancellationToken) =>
        Task.FromResult(Result.Success(node.GetPendingTransactions()));
}
