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

        // Галерея дизайнов: PostgreSQL text[]; пустой массив, а не null.
        builder.Property(p => p.Images)
            .HasColumnType("text[]")
            .HasDefaultValueSql("'{}'::text[]");

        builder.HasOne(p => p.ProductType)
            .WithMany(t => t.Products)
            .HasForeignKey(p => p.ProductTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Пороги баллов (ProductTypeId -> RequiredLevel):
        //   1 = 2 балла — Значок
        //   2 = 3 балла — Браслет
        //   3 = 5 баллов — Брелок
        //   4 = 8 баллов — Фигурка
        //   5 = 7 баллов — Картхолдер, Бутылка
        //   6 = 4 балла — Попсокет
        // Галереи указывают на файлы в frontend/public/gifts/<категория>/N.jpg.
        // Файлы кладёт владелец контента; отсутствующие картинки фронтенд
        // заменяет иконкой-заглушкой (onError), так что список безопасен.
        builder.HasData(
            new Product
            {
                Id = 1, Name = "Значок", Sku = "PIN-01", ProductTypeId = 1,
                Images = BuildGallery("badges", 6)
            },
            new Product
            {
                Id = 2, Name = "Брелок", Sku = "KEY-01", ProductTypeId = 3,
                Images = BuildGallery("keychains", 4)
            },
            new Product
            {
                Id = 3, Name = "Браслет", Sku = "BRC-01", ProductTypeId = 2,
                Images = BuildGallery("bracelets", 4)
            },
            new Product { Id = 4, Name = "Картхолдер", Sku = "CRD-01", ProductTypeId = 5 },
            new Product { Id = 5, Name = "Бутылка", Sku = "BTL-01", ProductTypeId = 5 },
            new Product { Id = 6, Name = "Фигурка", Sku = "FIG-01", ProductTypeId = 4 },
            new Product
            {
                Id = 7, Name = "Попсокет", Sku = "PPS-01", ProductTypeId = 6,
                Images = BuildGallery("popsockets", 4)
            }
        );
    }

    /// <summary>Пути к файлам галереи: /gifts/{folder}/{1..count}.jpg.</summary>
    private static string[] BuildGallery(string folder, int count) =>
        Enumerable.Range(1, count).Select(i => $"/gifts/{folder}/{i}.jpg").ToArray();
}
