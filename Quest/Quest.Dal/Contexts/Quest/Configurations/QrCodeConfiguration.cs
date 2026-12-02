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

        // Один активный QR-код на каждую активность квеста. Токены фиксированные
        // (детерминированные для сида). Включены на всё время мероприятия.
        builder.HasData(
            new QrCode { Id = 1, ActivityId = 1, Token = "33bff03a6257461db9c28301e6896d38", Enabled = true },
            new QrCode { Id = 2, ActivityId = 2, Token = "16daab952c9c49c1abf7031f18286a73", Enabled = true },
            new QrCode { Id = 3, ActivityId = 3, Token = "6fcd81d60ef349f697180dea4a322ddb", Enabled = true },
            new QrCode { Id = 4, ActivityId = 4, Token = "ddf3dcef03b4432cafb60e240a4c1aa4", Enabled = true },
            new QrCode { Id = 5, ActivityId = 5, Token = "1f536afa99b2418d99c3b6b29465ae7c", Enabled = true },
            new QrCode { Id = 6, ActivityId = 6, Token = "8755d29263ff4cfc9726bfd356e6e413", Enabled = true },
            new QrCode { Id = 7, ActivityId = 7, Token = "b5dd0b996b4047b3850ca9e522d094e4", Enabled = true },
            new QrCode { Id = 8, ActivityId = 8, Token = "576ade16eb974a54abea9d66ab77c8f9", Enabled = true }
        );
    }
}
