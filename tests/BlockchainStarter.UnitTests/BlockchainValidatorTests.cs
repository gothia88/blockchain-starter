using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Cryptography;
using BlockchainStarter.Domain.Transactions;
using BlockchainStarter.SharedKernel;
using Shouldly;
using Xunit;

namespace BlockchainStarter.UnitTests;

public class BlockchainValidatorTests
{
    [Fact]
    public void ValidateChainAndBuildState_ValidChain_ComputesBalancesAndNonces()
    {
        WalletKeyPair alice = WalletCrypto.GenerateKeyPair();
        WalletKeyPair bob = WalletCrypto.GenerateKeyPair();
        WalletKeyPair miner = WalletCrypto.GenerateKeyPair();

        Block genesis = Block.CreateGenesis(alice.Address);

        Transaction transfer = Transaction.CreateSigned(
            alice.PrivateKeyHex,
            bob.Address,
            amount: 15m,
            fee: 0.5m,
            nonce: 0,
            timestampUtc: DateTime.UtcNow);

        Transaction coinbase = Transaction.CreateCoinbase(
            miner.Address,
            Block.BaseBlockReward + transfer.Fee,
            blockIndex: 1,
            timestampUtc: DateTime.UtcNow);

        var block1 = new Block
        {
            Index = 1,
            TimestampUtc = DateTime.UtcNow,
            PreviousHash = genesis.Hash,
            Difficulty = 2,
            MinerAddress = miner.Address,
            Transactions = [coinbase, transfer],
        };

        block1.MerkleRoot = block1.ComputeMerkleRoot();
        ProofOfWork.Mine(block1);

        Result<IReadOnlyDictionary<string, AccountSnapshot>> result =
            BlockchainValidator.ValidateChainAndBuildState([genesis, block1]);

        result.IsSuccess.ShouldBeTrue();
        result.Value[alice.Address].Balance.ShouldBe(34.5m);
        result.Value[alice.Address].NextNonce.ShouldBe(1L);
        result.Value[bob.Address].Balance.ShouldBe(15m);
        result.Value[miner.Address].Balance.ShouldBe(50.5m);
    }

    [Fact]
    public void ValidateChainAndBuildState_ReplayNonce_FailsWithInvalidNonce()
    {
        WalletKeyPair alice = WalletCrypto.GenerateKeyPair();
        WalletKeyPair bob = WalletCrypto.GenerateKeyPair();

        Block genesis = Block.CreateGenesis(alice.Address);

        // First tx on height 1 uses nonce 5 instead of 0
        Transaction badNonceTx = Transaction.CreateSigned(
            alice.PrivateKeyHex,
            bob.Address,
            amount: 5m,
            fee: 0.1m,
            nonce: 5,
            timestampUtc: DateTime.UtcNow);

        Transaction coinbase = Transaction.CreateCoinbase(
            alice.Address,
            Block.BaseBlockReward + badNonceTx.Fee,
            blockIndex: 1,
            timestampUtc: DateTime.UtcNow);

        var block1 = new Block
        {
            Index = 1,
            TimestampUtc = DateTime.UtcNow,
            PreviousHash = genesis.Hash,
            Difficulty = 1,
            MinerAddress = alice.Address,
            Transactions = [coinbase, badNonceTx],
        };

        block1.MerkleRoot = block1.ComputeMerkleRoot();
        ProofOfWork.Mine(block1);

        Result<IReadOnlyDictionary<string, AccountSnapshot>> result =
            BlockchainValidator.ValidateChainAndBuildState([genesis, block1]);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Transactions.InvalidNonce");
    }

    [Fact]
    public void ValidateChainAndBuildState_BrokenPreviousHash_Fails()
    {
        WalletKeyPair alice = WalletCrypto.GenerateKeyPair();
        Block genesis = Block.CreateGenesis(alice.Address);

        Transaction coinbase = Transaction.CreateCoinbase(alice.Address, Block.BaseBlockReward, 1, DateTime.UtcNow);

        var block1 = new Block
        {
            Index = 1,
            TimestampUtc = DateTime.UtcNow,
            PreviousHash = Hash256.Compute("wrong-parent"),
            Difficulty = 1,
            MinerAddress = alice.Address,
            Transactions = [coinbase],
        };

        block1.MerkleRoot = block1.ComputeMerkleRoot();
        ProofOfWork.Mine(block1);

        Result<IReadOnlyDictionary<string, AccountSnapshot>> result =
            BlockchainValidator.ValidateChainAndBuildState([genesis, block1]);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Blockchain.BrokenPreviousHashLink");
    }
}
