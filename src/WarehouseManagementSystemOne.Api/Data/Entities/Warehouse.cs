namespace WarehouseManagementSystemOne.Api.Data.Entities;

public class WarehouseZone
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ZoneType { get; set; } = "Storage"; // Storage, Picking, Packing, Receiving, Shipping
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<WarehouseLocation> Locations { get; set; } = new List<WarehouseLocation>();
}

public class WarehouseLocation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty; // e.g., A-01-01-01 (Zone-Aisle-Rack-Shelf)
    public Guid? ZoneId { get; set; }
    public string? Description { get; set; }
    public LocationType Type { get; set; } = LocationType.Storage;
    public int MaxCapacity { get; set; }
    public decimal MaxWeight { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsPickable { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public WarehouseZone? Zone { get; set; }
    public ICollection<StockItem> StockItems { get; set; } = new List<StockItem>();
}

public enum LocationType
{
    Storage = 1,
    Picking = 2,
    Packing = 3,
    Receiving = 4,
    Shipping = 5,
    Quarantine = 6
}