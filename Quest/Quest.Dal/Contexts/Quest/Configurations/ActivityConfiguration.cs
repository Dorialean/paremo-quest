using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedOnAdd();
        builder.Property(a => a.Name).IsRequired().HasMaxLength(150);
        builder.Property(a => a.Description).HasMaxLength(300);
        builder.Property(a => a.ExclusiveGroupKey).HasMaxLength(100);
        builder.HasIndex(a => a.ExclusiveGroupKey);

        builder.HasOne(a => a.Zone)
            .WithMany(z => z.Activities)
            .HasForeignKey(a => a.ZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.ActivityType)
            .WithMany(t => t.Activities)
            .HasForeignKey(a => a.ActivityTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // 8 заданий квеста PAREMO, по 1 баллу каждое, по одному на зону.
        // ActivityTypeId: 1=single, 2=claw, 3=purchase, 4=photo (см. ActivityTypeConfiguration).
        builder.HasData(
            new Activity { Id = 1, ZoneId = 1, ActivityTypeId = 4, Name = "Фото в кубе, Сторона 1", Points = 1 },
            new Activity { Id = 2, ZoneId = 2, ActivityTypeId = 4, Name = "Фото в кубе, Сторона 2", Points = 1 },
            new Activity
            {
                Id = 3, ZoneId = 3, ActivityTypeId = 1, Name = "Подписка в MAX", Points = 1,
                Description = "Подпишись на канал фестиваля в MAX"
            },
            new Activity
            {
                Id = 4, ZoneId = 4, ActivityTypeId = 4, Name = "Фото в соцсетях", Points = 1,
                Description = "Выложи фото в любую соц.сеть"
            },
            new Activity
            {
                Id = 5, ZoneId = 5, ActivityTypeId = 2, Name = "Хватайка", Points = 1,
                Description = "Сделай одну попытку"
            },
            new Activity
            {
                Id = 6, ZoneId = 6, ActivityTypeId = 1, Name = "Лайк Фесту", Points = 1,
                Description = "Оставь впечатление о фестивале"
            },
            new Activity
            {
                Id = 7, ZoneId = 7, ActivityTypeId = 1, Name = "Лаунж", Points = 1,
                Description = "Поучаствуй в творческом мастер классе"
            },
            new Activity
            {
                Id = 8, ZoneId = 8, ActivityTypeId = 3, Name = "Игрушка", Points = 1,
                Description = "Купи игрушку на стенде ПАРЕМО"
            }
        );
    }
}
