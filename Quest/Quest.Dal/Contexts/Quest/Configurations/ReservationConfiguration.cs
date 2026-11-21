using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Dal.Contexts.Quest.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedOnAdd();
        builder.Property(r => r.BookingCode).IsRequired().HasMaxLength(100);
        builder.Property(r => r.MoscowDate).HasColumnType("date");
        builder.Property(r => r.CancellationReason).HasMaxLength(500);
        builder.HasIndex(r => r.BookingCode).IsUnique();

        builder.HasOne(r => r.User)
            .WithMany(u => u.Reservations)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.DailyStock)
            .WithMany(d => d.Reservations)
            .HasForeignKey(r => r.DailyStockId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}