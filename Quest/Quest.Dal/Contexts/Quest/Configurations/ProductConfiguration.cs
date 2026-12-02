using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.Name).IsRequired().HasMaxLength(150);
        builder.Property(p => p.Sku).IsRequired().HasMaxLength(50);
        builder.HasIndex(p => p.Sku).IsUnique();

        builder.HasOne(p => p.ProductType)
            .WithMany(t => t.Products)
            .HasForeignKey(p => p.ProductTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // 6 призов. ProductTypeId соответствует порогу баллов:
        // 1=Ур.2 (Значок), 2=Ур.6 (Браслет), 3=Ур.7 (Брелок), 4=Ур.8 (Фигурка/Картхолдер/Бутылка).
        builder.HasData(
            new Product { Id = 1, Name = "Значок", Sku = "PIN-01", ProductTypeId = 1 },
            new Product { Id = 2, Name = "Брелок", Sku = "KEY-01", ProductTypeId = 3 },
            new Product { Id = 3, Name = "Браслет", Sku = "BRC-01", ProductTypeId = 2 },
            new Product { Id = 4, Name = "Картхолдер", Sku = "CRD-01", ProductTypeId = 4 },
            new Product { Id = 5, Name = "Бутылка", Sku = "BTL-01", ProductTypeId = 4 },
            new Product { Id = 6, Name = "Фигурка", Sku = "FIG-01", ProductTypeId = 4 }
        );
    }
}
