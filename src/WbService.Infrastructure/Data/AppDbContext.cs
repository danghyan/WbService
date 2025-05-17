using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace WbService.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products { get; set; }
    public DbSet<ProductSize> ProductSizes { get; set; }
    public DbSet<Sale> Sales { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Box> Boxes => Set<Box>();
    public DbSet<Item> Items => Set<Item>();

    public DbSet<DmRequest> DmRequests { get; set; }
    public DbSet<DmOrder> DmOrders { get; set; }
    public DbSet<Dm> Dms { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>()
            .HasOne(o => o.Sale)
            .WithOne(s => s.Order)
            .HasForeignKey<Order>(o => o.Srid)         // внешний ключ у Order
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.ProductSize)
            .WithMany(p => p.Orders)
            .HasForeignKey(o => o.ProductSizeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sale>()
            .HasKey(s => s.SaleId); // теперь это основной ключ


        //Product 
        modelBuilder.Entity<Product>()
            .HasMany(p => p.Sizes)
            .WithOne(s => s.Product)
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.Cascade);


        modelBuilder.Entity<Shipment>().ToTable("shipments");
        modelBuilder.Entity<Box>().ToTable("boxes");
        modelBuilder.Entity<Item>().ToTable("items");

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(x => x.Id);
        });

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


        modelBuilder.Entity<DmRequest>().ToTable("DmRequest");
        modelBuilder.Entity<DmOrder>().ToTable("DmOrder");
        modelBuilder.Entity<Dm>().ToTable("Dms");
    }

}