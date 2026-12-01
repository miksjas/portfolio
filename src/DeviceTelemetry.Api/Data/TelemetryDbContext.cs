using Microsoft.EntityFrameworkCore;

namespace DeviceTelemetry.Api.Data;

public class TelemetryDbContext(DbContextOptions<TelemetryDbContext> options) : DbContext(options)
{
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Reading> Readings => Set<Reading>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Device>(entity =>
        {
            entity.Property(d => d.Name).HasMaxLength(100).IsRequired();
            entity.Property(d => d.Location).HasMaxLength(200);
            entity.HasIndex(d => d.Name).IsUnique();
        });

        modelBuilder.Entity<Reading>(entity =>
        {
            entity.Property(r => r.Unit).HasMaxLength(16).IsRequired();
            entity.HasIndex(r => new { r.DeviceId, r.RecordedAt });
            entity.HasOne(r => r.Device)
                .WithMany(d => d.Readings)
                .HasForeignKey(r => r.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
