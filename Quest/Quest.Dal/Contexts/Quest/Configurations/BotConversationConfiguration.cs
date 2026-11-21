using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class BotConversationConfiguration : IEntityTypeConfiguration<BotConversation>
{
    public void Configure(EntityTypeBuilder<BotConversation> builder)
    {
        builder.HasKey(b => b.VkUserId);

        builder.Property(b => b.State)
            .HasConversion<int>();

        builder.Property(b => b.ContextJson)
            .HasColumnType("text");

        builder.Property(b => b.UpdatedAt)
            .HasColumnType("timestamp with time zone");
    }
}