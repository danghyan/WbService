using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace WbService.Infrastructure.Data;

public class AppDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products { get; set; }
    public DbSet<ProductSize> ProductSizes { get; set; }
    public DbSet<Sale> Sales { get; set; }
    public DbSet<WbStock> WbStocks => Set<WbStock>();
    public DbSet<WbSupplySnapshot> WbSupplies => Set<WbSupplySnapshot>();
    public DbSet<WbSyncState> WbSyncStates => Set<WbSyncState>();
    public DbSet<Order> Orders { get; set; }
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Box> Boxes => Set<Box>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<DmRequest> DmRequests { get; set; }
    public DbSet<DmOrder> DmOrders { get; set; }
    public DbSet<Dm> Dms { get; set; }
    public DbSet<Subscriber> Subscribers { get; set; }
    public DbSet<Setting> Settings { get; set; }
    public DbSet<NotificationLog> NotificationLogs { get; set; } = default!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotificationLog>().ToTable("NotificationLog");

        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Subscriber>().ToTable("TgSubscriber");
        modelBuilder.Entity<Setting>().ToTable("Settings");


        modelBuilder.Entity<Order>().ToTable("OperationOrder");
        modelBuilder.Entity<Sale>().ToTable("OperationSale");

        modelBuilder.Entity<WbStock>(entity =>
        {
            entity.ToTable("WbStock");
            entity.HasKey(x => new { x.WarehouseId, x.NmId, x.ChrtId });
            entity.Property(x => x.Payload).HasColumnType("jsonb");
        });
        modelBuilder.Entity<WbSupplySnapshot>(entity =>
        {
            entity.ToTable("WbSupplySnapshot");
            entity.HasKey(x => new { x.IsPreorder, x.WbId });
            entity.Property(x => x.Header).HasColumnType("jsonb");
            entity.Property(x => x.Details).HasColumnType("jsonb");
            entity.Property(x => x.Goods).HasColumnType("jsonb");
            entity.Property(x => x.Packages).HasColumnType("jsonb");
        });
        modelBuilder.Entity<WbSyncState>().ToTable("WbSyncState").HasKey(x => x.Name);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.Sale)
            .WithOne(s => s.Order)
            .HasForeignKey<Order>(o => o.Srid)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.ProductSize)
            .WithMany(p => p.Orders)
            .HasForeignKey(o => o.ProductSizeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Sale>()
            .HasKey(s => s.SaleId);

        modelBuilder.Entity<Product>()
            .HasMany(p => p.Sizes)
            .WithOne(s => s.Product)
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Shipment>().ToTable("Shipment");
        modelBuilder.Entity<Box>().ToTable("ShipmentBox");
        modelBuilder.Entity<Item>().ToTable("ShipmentItem");

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(x => x.Id);
        });

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.Date).HasColumnName("date");
            entity.Property(e => e.IsDone).HasColumnName("isdone");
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
            entity.Property(e => e.ProductSizeId).HasColumnName("productsizeid");
            entity.Property(e => e.DataMatrixId).HasColumnName("datamatrixid");
        });

        modelBuilder.Entity<Product>().ToTable("Product");
        modelBuilder.Entity<ProductSize>().ToTable("ProductSize");

        modelBuilder.Entity<Box>()
            .HasOne(b => b.Shipment)
            .WithMany(s => s.Boxes)
            .HasForeignKey(b => b.ShipmentId);

        modelBuilder.Entity<Item>()
            .HasOne(i => i.Box)
            .WithMany(b => b.Items)
            .HasForeignKey(i => i.BoxId);

        // Dm - ProductSize (Many-to-One)
        modelBuilder.Entity<Dm>()
            .HasOne(d => d.ProductSize)
            .WithMany(p => p.Dms)
            .HasForeignKey(d => d.ProductSizeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Item - ProductSize (Many-to-One)
        modelBuilder.Entity<Item>()
            .HasOne(i => i.ProductSize)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.ProductSizeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Item - Dm (One-to-One)
        modelBuilder.Entity<Item>()
            .HasOne(i => i.Dm)
            .WithOne()
            .HasForeignKey<Item>(i => i.DataMatrixId)
            .OnDelete(DeleteBehavior.Restrict);

        // DmRequest - ProductSize (Many-to-One)
        modelBuilder.Entity<DmRequest>()
            .HasOne(dr => dr.ProductSize)
            .WithMany(ps => ps.DmRequests)
            .HasForeignKey(dr => dr.ProductSizeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DmRequest>().ToTable("DmRequest");
        modelBuilder.Entity<DmOrder>().ToTable("DmOrder");
        modelBuilder.Entity<Dm>().ToTable("Dms");
    }

}
