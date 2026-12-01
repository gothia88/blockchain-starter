namespace BlockchainStarter.SharedKernel;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
