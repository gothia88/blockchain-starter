namespace BlockchainStarter.Web.Services;

public sealed record WalletDto(string Address, string PublicKeyHex, string PrivateKeyHex);

public sealed record TransactionDto(
    string Id,
    string SenderAddress,
    string SenderPublicKey,
    string RecipientAddress,
    decimal Amount,
    decimal Fee,
    long Nonce,
    DateTime TimestampUtc,
    string? Data,
    string Signature,
    int? BlockIndex,
    bool IsCoinbase);

public sealed record BlockDto(
    int Index,
    DateTime TimestampUtc,
    string PreviousHash,
    string MerkleRoot,
    int Difficulty,
    long Nonce,
    string MinerAddress,
    string Hash,
    IReadOnlyList<TransactionDto> Transactions);

public sealed record ChainVerificationDto(
    bool IsValid,
    int BlockHeight,
    double CumulativeWork,
    string TipHash,
    int AccountCount,
    string? FailureCode,
    string? FailureDescription);

public sealed record MerkleProofStepDto(string SiblingHash, bool IsLeftSibling);

public sealed record MerkleProofDto(
    int BlockIndex,
    string BlockHash,
    string TransactionId,
    string MerkleRoot,
    bool IsVerified,
    IReadOnlyList<MerkleProofStepDto> Steps);

public sealed record AccountOverviewDto(
    string Address,
    decimal ConfirmedBalance,
    decimal PendingOutgoingAmount,
    decimal AvailableBalance,
    long ConfirmedNextNonce,
    long NextAvailableNonce,
    IReadOnlyList<TransactionDto> ConfirmedTransactions,
    IReadOnlyList<TransactionDto> PendingTransactions);

public sealed record SignTransactionRequestDto(
    string PrivateKeyHex,
    string RecipientAddress,
    decimal Amount,
    decimal Fee = 0.01m,
    long? Nonce = null,
    string? Data = null,
    bool SubmitToMempool = true);

public sealed record MineBlockRequestDto(string MinerAddress, int? Difficulty = 2);
