using BlockchainStarter.Domain.Blocks;
using BlockchainStarter.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlockchainStarter.Infrastructure.Database;

public sealed class BlockchainDbContext(DbContextOptions<BlockchainDbContext> options)
    : DbContext(options)
{
    public DbSet<Block> Blocks => Set<Block>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BlockchainDbContext).Assembly);
    }
}

internal sealed class BlockConfiguration : IEntityTypeConfiguration<Block>
{
    public void Configure(EntityTypeBuilder<Block> builder)
    {
        builder.ToTable("blocks");
        builder.HasKey(b => b.Index);
        builder.Property(b => b.Index).ValueGeneratedNever();

        builder.Property(b => b.Hash).HasMaxLength(64).IsRequired();
        builder.Property(b => b.PreviousHash).HasMaxLength(64).IsRequired();
        builder.Property(b => b.MerkleRoot).HasMaxLength(64).IsRequired();
        builder.Property(b => b.MinerAddress).HasMaxLength(64).IsRequired();

        builder.HasIndex(b => b.Hash).IsUnique();

        builder.Ignore(b => b.DomainEvents);

        builder.HasMany(b => b.Transactions)
            .WithOne()
            .HasForeignKey(tx => tx.BlockIndex)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");
        builder.HasKey(tx => tx.Id);
        builder.Property(tx => tx.Id).HasMaxLength(64).ValueGeneratedNever();

        builder.Property(tx => tx.SenderAddress).HasMaxLength(64).IsRequired();
        builder.Property(tx => tx.SenderPublicKey).HasMaxLength(256).IsRequired();
        builder.Property(tx => tx.RecipientAddress).HasMaxLength(64).IsRequired();
        builder.Property(tx => tx.Amount).HasPrecision(18, 8);
        builder.Property(tx => tx.Fee).HasPrecision(18, 8);
        builder.Property(tx => tx.Data).HasMaxLength(512);
        builder.Property(tx => tx.Signature).HasMaxLength(256).IsRequired();

        builder.HasIndex(tx => tx.SenderAddress);
        builder.HasIndex(tx => tx.RecipientAddress);
        builder.HasIndex(tx => new { tx.BlockIndex, tx.PositionInBlock }).IsUnique();
    }
}
