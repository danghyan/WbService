using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Fwb.Core.Entities;
using WbService.Infrastructure.Data;
using WbService.Notification.Interfaces;


public class DbService : IDbService
{
    private readonly AppDbContext _db;

    public DbService(AppDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(NotificationLog entry, CancellationToken ct = default)
    {
        if (entry.Created == default)
            entry.Created = DateTime.Now;

        _db.Set<NotificationLog>().Add(entry);
        await _db.SaveChangesAsync(ct);
    }
}
