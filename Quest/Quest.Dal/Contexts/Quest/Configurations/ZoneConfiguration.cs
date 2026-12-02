using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

/// <summary>Зоны стенда PAREMO (8 штук). Order задаёт порядок отображения.</summary>
public class ZoneConfiguration : IEntityTypeConfiguration<Zone>
{
    public void Configure(EntityTypeBuilder<Zone> builder)
    {
        builder.HasKey(z => z.Id);
        builder.Property(z => z.Id).ValueGeneratedOnAdd();
        builder.Property(z => z.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(z => z.Order);
        builder.HasData(
            new Zone { Id = 1, Name = "Фотокуб-A", Order = 1 },
            new Zone { Id = 2, Name = "Фотокуб-B", Order = 2 },
            new Zone { Id = 3, Name = "Подписка MAX", Order = 3 },
            new Zone { Id = 4, Name = "Фото в соцсетях", Order = 4 },
            new Zone { Id = 5, Name = "Хватайка", Order = 5 },
            new Zone { Id = 6, Name = "Лайк Фесту", Order = 6 },
            new Zone { Id = 7, Name = "Лаунж", Order = 7 },
            new Zone { Id = 8, Name = "Игрушка", Order = 8 }
        );
    }
}
