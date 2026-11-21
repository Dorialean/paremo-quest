using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class QrCodeConfiguration : IEntityTypeConfiguration<QrCode>
{
    public void Configure(EntityTypeBuilder<QrCode> builder)
    {
        builder.HasKey(q => q.Id);
        builder.Property(q => q.Id).ValueGeneratedOnAdd();
        builder.Property(q => q.Token).IsRequired().HasMaxLength(250);
        builder.HasIndex(q => q.Token).IsUnique();

        builder.HasOne(q => q.Activity)
            .WithMany(a => a.QrCodes)
            .HasForeignKey(q => q.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}