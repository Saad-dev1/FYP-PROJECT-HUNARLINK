using HunarLink.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HunarLink.Infrastructure.Persistence.Configurations;

public class WalletConfiguration : IEntityTypeConfiguration<Wallet>
{
    public void Configure(EntityTypeBuilder<Wallet> builder)
    {
        builder.ToTable("Wallets");
        builder.Property(w => w.Balance).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
        builder.HasIndex(w => w.UserId).IsUnique();

        // Balance is read-modify-write in the credit workflows; making it a
        // concurrency token turns a lost update (two writers both starting from
        // the same balance) into a failed save rather than a wrong balance.
        builder.Property(w => w.Balance).IsConcurrencyToken();
    }
}
