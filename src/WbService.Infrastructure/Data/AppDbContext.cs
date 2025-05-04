using Fwb.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace WbService.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<WbProduct> Products { get; set; }
}