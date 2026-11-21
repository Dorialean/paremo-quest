using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id)
            .ValueGeneratedOnAdd();
        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(100);
        builder.HasIndex(r => r.Name)
            .IsUnique();
        builder.HasData(Seed());
    }

    private static Role[] Seed() =>
    [
        new()
        {
            Id = 1,
            Name = "Пользователь"
        },
        new()
        {
            Id = 2,
            Name = "Сотрудник зоны"
        },
        new() 
        {
            Id = 3,
            Name = "Сотрудник выдачи"
        },
        new() 
        {
            Id = 4,
            Name = "Администратор"
        }
    ];
}
