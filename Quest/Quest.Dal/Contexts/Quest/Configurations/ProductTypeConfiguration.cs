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

        // Пороги (цена в баллах):
        // 2 — Значок; 3 — Браслет; 4 — Попсокет; 5 — Брелок;
        // 7 — Картхолдер и Бутылка; 8 — Фигурка.
        builder.HasData(
            new ProductType { Id = 1, Name = "Уровень 2", RequiredLevel = 2 },
            new ProductType { Id = 2, Name = "Уровень 3", RequiredLevel = 3 },
            new ProductType { Id = 3, Name = "Уровень 5", RequiredLevel = 5 },
            new ProductType { Id = 4, Name = "Уровень 8", RequiredLevel = 8 },
            new ProductType { Id = 5, Name = "Уровень 7", RequiredLevel = 7 },
            new ProductType { Id = 6, Name = "Уровень 4", RequiredLevel = 4 }
        );
    }
}
