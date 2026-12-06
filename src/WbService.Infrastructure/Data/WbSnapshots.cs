namespace WbService.Infrastructure.Data;

public sealed class WbStock
{
    public long WarehouseId { get; set; }
    public long NmId { get; set; }
    public long ChrtId { get; set; }
    public string? WarehouseName { get; set; }
    public string? RegionName { get; set; }
    public int Quantity { get; set; }
    public int InWayToClient { get; set; }
    public int InWayFromClient { get; set; }
    public string Payload { get; set; } = "{}";
}

public sealed class WbSupplySnapshot
{
    public bool IsPreorder { get; set; }
    public long WbId { get; set; }
    public long PreorderId { get; set; }
    public int StatusId { get; set; }
    public DateTimeOffset? SourceUpdatedAt { get; set; }
    public DateTimeOffset SyncedAt { get; set; }
    public string Header { get; set; } = "{}";
    public string Details { get; set; } = "{}";
    public string Goods { get; set; } = "[]";
    public string Packages { get; set; } = "[]";
}

public sealed class WbSyncState
{
    public string Name { get; set; } = "";
    public string? Cursor { get; set; }
    public DateTimeOffset SyncedAt { get; set; }
}
