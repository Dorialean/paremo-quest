using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class DailyStockConfiguration : IEntityTypeConfiguration<DailyStock>
{
    public void Configure(EntityTypeBuilder<DailyStock> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedOnAdd();
        builder.HasIndex(d => new { d.ProductId, d.Date }).IsUnique();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DailyStocks_Quota", "\"Quota\" >= 0");
            t.HasCheckConstraint("CK_DailyStocks_Reserved", "\"Reserved\" >= 0");
            t.HasCheckConstraint("CK_DailyStocks_Issued", "\"Issued\" >= 0");
            t.HasCheckConstraint("CK_DailyStocks_Total", "\"Reserved\" + \"Issued\" <= \"Quota\"");
        });

        builder.HasOne(d => d.Product)
            .WithMany(p => p.DailyStocks)
            .HasForeignKey(d => d.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}