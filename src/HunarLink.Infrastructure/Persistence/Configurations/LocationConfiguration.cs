using HunarLink.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HunarLink.Infrastructure.Persistence.Configurations;

public class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("Locations");
        builder.Property(l => l.AreaName).IsRequired().HasMaxLength(100);
        builder.Property(l => l.City).HasMaxLength(100);
        builder.HasIndex(l => l.AreaName).IsUnique();
    }
}
