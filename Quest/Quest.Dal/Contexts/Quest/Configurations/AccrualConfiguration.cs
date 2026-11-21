using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class AccrualConfiguration : IEntityTypeConfiguration<Accrual>
{
    public void Configure(EntityTypeBuilder<Accrual> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.Property(a => a.OperationKey).IsRequired().HasMaxLength(100);
        builder.Property(a => a.MoscowDate).HasColumnType("date");
        builder.Property(a => a.ExclusiveGroupKey).HasMaxLength(100);

        // «Одно задание = один зачёт на пользователя» и защита от параллелизма.
        builder.HasIndex(a => new { a.UserId, a.ActivityId }).IsUnique();
        // Защита дублей и повторных запросов по уникальному ключу операции.
        builder.HasIndex(a => a.OperationKey).IsUnique();
        // Обычный индекс для группировки по ключу взаимоисключающей группы.
        builder.HasIndex(a => a.ExclusiveGroupKey);

        builder.HasOne(a => a.User)
            .WithMany(u => u.Accruals)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Activity)
            .WithMany(x => x.Accruals)
            .HasForeignKey(a => a.ActivityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.QrCode)
            .WithMany(q => q.Accruals)
            .HasForeignKey(a => a.QrCodeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}