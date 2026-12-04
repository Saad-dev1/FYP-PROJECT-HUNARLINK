using HunarLink.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HunarLink.Infrastructure.Persistence.Configurations;

public class BidConfiguration : IEntityTypeConfiguration<Bid>
{
    public void Configure(EntityTypeBuilder<Bid> builder)
    {
        builder.ToTable("Bids");
        builder.Property(b => b.CreditAmount).HasColumnType("decimal(18,2)");
        builder.Property(b => b.Message).HasMaxLength(500);
        builder.Property(b => b.VisitCharge).HasColumnType("decimal(18,2)");
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);

        // SRS UC-5 business rule: "a provider may not bid twice on the same open request".
        builder.HasIndex(b => new { b.ServiceRequestId, b.ProviderId }).IsUnique();

        builder.HasOne(b => b.Provider)
            .WithMany(u => u.SubmittedBids)
            .HasForeignKey(b => b.ProviderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
