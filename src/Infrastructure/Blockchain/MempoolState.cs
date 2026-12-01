using BlockchainStarter.Domain.Transactions;

namespace BlockchainStarter.Infrastructure.Blockchain;

/// <summary>
/// Process-wide singleton holding the node's unconfirmed transaction pool (mempool),
/// known peers, and the serialization lock for mining and state transitions.
/// </summary>
public sealed class MempoolState : IDisposable
{
    private readonly List<Transaction> _pending = [];
    private readonly HashSet<string> _peers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Lock _syncRoot = new();

    public SemaphoreSlim Gate { get; } = new(1, 1);

    public IReadOnlyList<Transaction> GetSnapshot()
    {
        lock (_syncRoot)
        {
            return [.. _pending];
        }
    }

    public bool Contains(string transactionId)
    {
        lock (_syncRoot)
        {
            return _pending.Any(tx => string.Equals(tx.Id, transactionId, StringComparison.OrdinalIgnoreCase));
        }
    }

    public void Add(Transaction transaction)
    {
        lock (_syncRoot)
        {
            _pending.Add(transaction);
        }
    }

    public void RemoveMined(IEnumerable<string> transactionIds)
    {
        HashSet<string> ids = new(transactionIds, StringComparer.OrdinalIgnoreCase);

        lock (_syncRoot)
        {
            _pending.RemoveAll(tx => ids.Contains(tx.Id));
        }
    }

    public void Clear()
    {
        lock (_syncRoot)
        {
            _pending.Clear();
        }
    }

    public bool RegisterPeer(string peerBaseUrl)
    {
        lock (_syncRoot)
        {
            return _peers.Add(peerBaseUrl.TrimEnd('/'));
        }
    }

    public IReadOnlyCollection<string> GetPeers()
    {
        lock (_syncRoot)
        {
            return [.. _peers];
        }
    }

    public void Dispose() => Gate.Dispose();
}
