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

        // Квоты на 3–6 декабря 2026, одинаковые на каждый день:
        // Значок 750, Брелок 350, Браслет 500, Картхолдер 100,
        // Бутылка 25, Фигурка 100, Попсокет 500.
        // ProductId: 1=Значок, 2=Брелок, 3=Браслет, 4=Картхолдер,
        //            5=Бутылка, 6=Фигурка, 7=Попсокет.
        var day1 = new DateOnly(2026, 12, 3);
        var day2 = new DateOnly(2026, 12, 4);
        var day3 = new DateOnly(2026, 12, 5);
        var day4 = new DateOnly(2026, 12, 6);

        int[] quotas = [750, 350, 500, 100, 25, 100, 500]; // по ProductId 1..7

        builder.HasData(BuildStocks(day1, 1, quotas));
        builder.HasData(BuildStocks(day2, 8, quotas));
        builder.HasData(BuildStocks(day3, 15, quotas));
        builder.HasData(BuildStocks(day4, 22, quotas));
    }

    private static DailyStock[] BuildStocks(DateOnly date, int firstId, int[] quotas)
    {
        var result = new DailyStock[quotas.Length];
        for (var i = 0; i < quotas.Length; i++)
        {
            var productId = i + 1;
            result[i] = new DailyStock
            {
                Id = firstId + i,
                ProductId = productId,
                Date = date,
                Quota = quotas[i],
                Reserved = 0,
                Issued = 0
            };
        }

        return result;
    }
}
