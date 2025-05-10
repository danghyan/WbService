using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace WbService.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    //public DbSet<WbProduct> Products { get; set; }
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Box> Boxes => Set<Box>();
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Shipment>().ToTable("shipments");
        modelBuilder.Entity<Box>().ToTable("boxes");
        modelBuilder.Entity<Item>().ToTable("items");

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.Date).HasColumnName("date");
        });

        modelBuilder.Entity<Box>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.ShipmentId).HasColumnName("shipmentid");
            entity.Property(e => e.Name).HasColumnName("boxnumber");
            entity.Property(e => e.Date).HasColumnName("date");
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.BoxId).HasColumnName("boxid");
            entity.Property(e => e.BarCode).HasColumnName("barcode");
            entity.Property(e => e.DataMatrix).HasColumnName("datamatrix");
            entity.Property(e => e.Date).HasColumnName("date");
        });

        modelBuilder.Entity<Box>()
            .HasOne(b => b.Shipment)
            .WithMany(s => s.Boxes)
            .HasForeignKey(b => b.ShipmentId);

        modelBuilder.Entity<Item>()
            .HasOne(i => i.Box)
            .WithMany(b => b.Items)
            .HasForeignKey(i => i.BoxId);
    }

}