using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class ActivityTypeConfiguration : IEntityTypeConfiguration<ActivityType>
{
    public void Configure(EntityTypeBuilder<ActivityType> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.Property(a => a.Name).IsRequired().HasMaxLength(50);
        builder.Property(a => a.Code).IsRequired().HasMaxLength(50);
        builder.HasIndex(a => a.Name).IsUnique();
        builder.HasIndex(a => a.Code).IsUnique();
        builder.HasData(
            new ActivityType { Id = 1, Name = "Single", Code = "single" },
            new ActivityType { Id = 2, Name = "Hvatayka", Code = "claw" },
            new ActivityType { Id = 3, Name = "Purchase", Code = "purchase", MaxTotalPoints = 8 },
            new ActivityType { Id = 4, Name = "Photo", Code = "photo" }
        );
    }
}