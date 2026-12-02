using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

/// <summary>Категории призов с порогом баллов (RequiredLevel = минимальный баланс для доступа).
/// Пороги соответствуют призовой механике мероприятия PAREMO (макс. 8 баллов).</summary>
public class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
{
    public void Configure(EntityTypeBuilder<ProductType> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.Name).IsRequired().HasMaxLength(50);
        builder.HasIndex(p => p.Name).IsUnique();
        builder.HasData(
            new ProductType { Id = 1, Name = "Уровень 2", RequiredLevel = 2 },
            new ProductType { Id = 2, Name = "Уровень 6", RequiredLevel = 6 },
            new ProductType { Id = 3, Name = "Уровень 7", RequiredLevel = 7 },
            new ProductType { Id = 4, Name = "Уровень 8", RequiredLevel = 8 }
        );
    }
}
