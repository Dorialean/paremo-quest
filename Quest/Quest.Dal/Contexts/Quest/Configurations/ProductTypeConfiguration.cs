using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
{
    public void Configure(EntityTypeBuilder<ProductType> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.Name).IsRequired().HasMaxLength(50);
        builder.HasIndex(p => p.Name).IsUnique();
        builder.HasData(
            new ProductType { Id = 1, Name = "Малый", RequiredLevel = 4 },
            new ProductType { Id = 2, Name = "Средний", RequiredLevel = 12 },
            new ProductType { Id = 3, Name = "Большой", RequiredLevel = 22 },
            new ProductType { Id = 4, Name = "Суперприз", RequiredLevel = 32 }
        );
    }
}