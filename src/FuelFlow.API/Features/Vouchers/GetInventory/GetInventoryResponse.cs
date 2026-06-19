namespace FuelFlow.Features.Vouchers.GetInventory;

public sealed record InventoryItemDto(
    string Provider,
    FuelType FuelType,
    decimal Liters,
    int Available,
    int Assigned,
    int Used,
    int Expired,
    int Total
);

public sealed record GetInventoryResponse(List<InventoryItemDto> Inventory);
