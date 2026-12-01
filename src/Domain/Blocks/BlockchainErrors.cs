using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Domain.Blocks;

public static class BlockchainErrors
{
    public static Error EmptyChain() =>
        Error.Problem("Blockchain.EmptyChain", "The blockchain does not contain a genesis block.");

    public static Error BlockNotFound(int index) =>
        Error.NotFound("Blockchain.BlockNotFound", $"Block at height {index} was not found.");

    public static Error TransactionNotFound(string transactionId) =>
        Error.NotFound("Blockchain.TransactionNotFound", $"Transaction '{transactionId}' was not found.");

    public static Error InvalidBlockIndex(int expected, int actual) =>
        Error.Problem("Blockchain.InvalidBlockIndex", $"Expected block index {expected}, found {actual}.");

    public static Error BrokenPreviousHashLink(int index) =>
        Error.Problem("Blockchain.BrokenPreviousHashLink", $"Block #{index} has a PreviousHash that does not match Block #{index - 1}.");

    public static Error InvalidMerkleRoot(int index) =>
        Error.Problem("Blockchain.InvalidMerkleRoot", $"Block #{index} MerkleRoot does not match its transactions.");

    public static Error InvalidProofOfWork(int index) =>
        Error.Problem("Blockchain.InvalidProofOfWork", $"Block #{index} Hash or Proof-of-Work is invalid.");

    public static Error MissingCoinbase(int index) =>
        Error.Problem("Blockchain.MissingCoinbase", $"Block #{index} must contain exactly one coinbase transaction.");

    public static Error InvalidCoinbaseReward(int index) =>
        Error.Problem("Blockchain.InvalidCoinbaseReward", $"Block #{index} coinbase reward exceeds base reward + fees.");
}
