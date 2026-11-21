using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class BalanceAdjustmentConfiguration : IEntityTypeConfiguration<BalanceAdjustment>
{
    public void Configure(EntityTypeBuilder<BalanceAdjustment> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedOnAdd();

        builder.Property(b => b.Reason).IsRequired().HasMaxLength(500);
        builder.Property(b => b.CreatedAt).HasColumnType("timestamp with time zone");
        builder.Property(b => b.MoscowDate).HasColumnType("date");

        builder.HasIndex(b => b.UserId);
        builder.HasIndex(b => b.AdjustedByUserId);

        builder.HasOne(b => b.User)
            .WithMany(u => u.BalanceAdjustments)
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.AdjustedByUser)
            .WithMany(u => u.BalanceAdjustmentsMade)
            .HasForeignKey(b => b.AdjustedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}