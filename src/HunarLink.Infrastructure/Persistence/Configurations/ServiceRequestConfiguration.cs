using HunarLink.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HunarLink.Infrastructure.Persistence.Configurations;

public class ServiceRequestConfiguration : IEntityTypeConfiguration<ServiceRequest>
{
    public void Configure(EntityTypeBuilder<ServiceRequest> builder)
    {
        builder.ToTable("ServiceRequests");
        builder.Property(r => r.Title).IsRequired().HasMaxLength(150);
        builder.Property(r => r.Description).IsRequired().HasMaxLength(2000);
        builder.Property(r => r.CreditBudget).HasColumnType("decimal(18,2)");
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);

        // Optimistic concurrency: UPDATE ... WHERE Status = <value we read>. If two
        // calls race through the same transition (e.g. a double-clicked "Confirm
        // completion"), only the first save matches; the other fails instead of
        // repeating the credit movement.
        builder.Property(r => r.Status).IsConcurrencyToken();

        builder.Property(r => r.CancellationReason).HasMaxLength(300);

        builder.Property(r => r.ServiceMode).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ArrivalCode).HasMaxLength(4);
        builder.Property(r => r.RevisedCreditAmount).HasColumnType("decimal(18,2)");
        builder.Property(r => r.OriginalCreditAmount).HasColumnType("decimal(18,2)");
        builder.Property(r => r.RevisionReason).HasMaxLength(300);
        builder.Property(r => r.RevisionStatus).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(r => r.Requester)
            .WithMany(u => u.PostedRequests)
            .HasForeignKey(r => r.RequesterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Category)
            .WithMany()
            .HasForeignKey(r => r.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Location)
            .WithMany()
            .HasForeignKey(r => r.LocationId)
            .OnDelete(DeleteBehavior.Restrict);

        // A request's AssignedBid must belong to that same request; enforced at
        // the application layer (assignment workflow), kept nullable/no-action here
        // to avoid a multiple-cascade-path error with the Bids relationship below.
        builder.HasOne(r => r.AssignedBid)
            .WithMany()
            .HasForeignKey(r => r.AssignedBidId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(r => r.Bids)
            .WithOne(b => b.ServiceRequest)
            .HasForeignKey(b => b.ServiceRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
