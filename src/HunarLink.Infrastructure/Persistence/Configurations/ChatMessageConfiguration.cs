using HunarLink.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HunarLink.Infrastructure.Persistence.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages");
        // Body may be empty when the message is just a photo.
        builder.Property(m => m.Body).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.ImageDataUrl).HasColumnType("nvarchar(max)");

        // A conversation is (request, provider); messages are read in time order.
        builder.HasIndex(m => new { m.ServiceRequestId, m.ProviderId, m.CreatedAtUtc });

        builder.HasOne(m => m.ServiceRequest)
            .WithMany()
            .HasForeignKey(m => m.ServiceRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Provider)
            .WithMany()
            .HasForeignKey(m => m.ProviderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
