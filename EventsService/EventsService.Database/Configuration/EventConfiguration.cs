using EventsService.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventsService.Database.Configuration;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events", t =>
        {
            t.HasCheckConstraint("CK_Events_Seats", @$"""{nameof(Event.TotalSeats)}"" > 0 and ""{nameof(Event.ReservedSeats)}"" >= 0");
            t.HasCheckConstraint("CK_Events_StartEnd", @$"""{nameof(Event.StartAt)}"" < ""{nameof(Event.EndAt)}""");
        });

        builder.Property(e => e.Id).IsRequired().ValueGeneratedNever();
        builder.Property(e => e.Title).IsRequired().HasMaxLength(200);
        builder.Property(e => e.StartAt).IsRequired();
        builder.Property(e => e.EndAt).IsRequired();
        builder.Property(e => e.TotalSeats).IsRequired();
        builder.Property(e => e.ReservedSeats).IsRequired().HasDefaultValue(0);
        
        builder.Property(e => e.FillRate)
            .HasColumnType("NUMERIC(5,2)")
            .HasComputedColumnSql
            (
                $@"COALESCE(""{nameof(Event.ReservedSeats)}"" * 100.0 / NULLIF(""{nameof(Event.TotalSeats)}"", 0), 0)", 
                stored: true
            )
            .ValueGeneratedOnAddOrUpdate()
            .Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        
        builder.Ignore(e => e.AvailableSeats);

        builder.HasKey(e => e.Id);
        builder.HasIndex(e => e.StartAt).IsDescending().HasDatabaseName("IX_Events_StartAt_Desc");
        builder.HasIndex(e => e.FillRate).IsDescending().HasDatabaseName("IX_Events_FillRate_Desc");
    }
}