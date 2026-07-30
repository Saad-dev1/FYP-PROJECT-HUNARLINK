using HunarLink.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HunarLink.Infrastructure.Persistence.Configurations;

public class RatingConfiguration : IEntityTypeConfiguration<Rating>
{
    public void Configure(EntityTypeBuilder<Rating> builder)
    {
        builder.ToTable("Ratings");
        builder.Property(r => r.Comment).HasMaxLength(1000);

        builder.HasOne(r => r.ServiceRequest)
            .WithMany(sr => sr.Ratings)
            .HasForeignKey(r => r.ServiceRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Rater)
            .WithMany()
            .HasForeignKey(r => r.RaterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Ratee)
            .WithMany()
            .HasForeignKey(r => r.RateeId)
            .OnDelete(DeleteBehavior.Restrict);

        // SRS UC-10 business rule: rating can only be submitted once per
        // completed job, by each party.
        builder.HasIndex(r => new { r.ServiceRequestId, r.RaterId }).IsUnique();
    }
}
