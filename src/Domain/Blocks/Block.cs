using System.Globalization;
using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;

namespace BlockchainStarter.Domain.Blocks;

public sealed class Block : Entity
{
    public const decimal BaseBlockReward = 50m;
    public const int DefaultDifficulty = 3;

    public int Index { get; set; }

    public DateTime TimestampUtc { get; set; }

    public string PreviousHash { get; set; } = Hash256.Zero;

    public string MerkleRoot { get; set; } = Hash256.Zero;

    public int Difficulty { get; set; } = DefaultDifficulty;

    public long Nonce { get; set; }

    public string MinerAddress { get; set; } = string.Empty;

    public string Hash { get; set; } = string.Empty;

    public List<Transaction> Transactions { get; set; } = [];

    public string ComputeMerkleRoot() =>
        MerkleTree.ComputeRoot([.. Transactions.Select(tx => tx.Id)]);

    public string ComputeHeaderHash(long nonce)
    {
        DateTime utc = DateTime.SpecifyKind(TimestampUtc, DateTimeKind.Utc);
        return Hash256.Compute(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{Index}|{utc:O}|{PreviousHash}|{MerkleRoot}|{Difficulty}|{nonce}|{MinerAddress}"));
    }

    public static Block CreateGenesis(string genesisAddress)
    {
        var genesisTimestamp = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Transaction coinbase = Transaction.CreateCoinbase(genesisAddress, BaseBlockReward, 0, genesisTimestamp);

        var genesis = new Block
        {
            Index = 0,
            TimestampUtc = genesisTimestamp,
            PreviousHash = Hash256.Zero,
            Difficulty = 2,
            MinerAddress = genesisAddress,
            Transactions = [coinbase],
        };

        genesis.MerkleRoot = genesis.ComputeMerkleRoot();
        ProofOfWork.Mine(genesis);

        return genesis;
    }
}
