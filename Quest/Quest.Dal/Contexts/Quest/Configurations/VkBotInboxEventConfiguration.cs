using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class VkBotInboxEventConfiguration : IEntityTypeConfiguration<VkBotInboxEvent>
{
    public void Configure(EntityTypeBuilder<VkBotInboxEvent> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedOnAdd();

        builder.Property(e => e.EventId).IsRequired().HasMaxLength(100);
        builder.Property(e => e.EventType).IsRequired().HasMaxLength(100);
        builder.Property(e => e.PayloadJson).IsRequired().HasColumnType("text");
        builder.Property(e => e.LastError).HasColumnType("text");

        builder.Property(e => e.Status)
            .HasConversion<int>();

        builder.Property(e => e.ReceivedAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(e => e.ProcessedAt)
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(e => e.EventId).IsUnique();
    }
}