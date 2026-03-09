using Microsoft.EntityFrameworkCore;
using Servicentre.Database;

namespace Servicentre.ReceptionsPlus.App.Services;

public class WarehouseService {
    private readonly ServicentreContext _servicentreContext;
    private readonly ILogger<WarehouseService> _logger;

    public WarehouseService(
        ILogger<WarehouseService> logger,
        ServicentreContext servicentreContext
        ) {
        _servicentreContext = servicentreContext;
        _logger = logger;
    }

    public async Task<List<Warehouse>> GetWarehouses() => await _servicentreContext.Warehouses.ToListAsync();
    public async Task<Warehouse?> GetWarehouseById(int id) => await _servicentreContext.Warehouses.FirstOrDefaultAsync(x => x.Id == id);

    public async Task AddTrace(
        Usager user,
        AcombaProduct productAco,
        int warehouseId,
        WhsLogRefType referenceType,
        string referenceNo,
        double qty,
        string comment
    ) {
        var warehouse = await _servicentreContext.Warehouses.FirstAsync(x => x.Id == warehouseId);
        var warehouseLocation = await _servicentreContext.Warehouselocations.FirstAsync(x => x.Id == warehouse.Id && x.IsDefaultLocation.Value);
        var whsLogTransId = await _servicentreContext.GetNextIdAsync("WarehouseLogTrans");
        var whsLogTransProdId = await _servicentreContext.GetNextIdAsync("WarehouseLogTransProducts");
        var whsLogTransProdLocId = await _servicentreContext.GetNextIdAsync("WarehouseLogTransProductLocations");
        // --
        var whsLogTrans = new WarehouseLogTran() {
            Id = whsLogTransId,
            TransDateTime = DateTime.Now,
            UserId = (int)user.Noth, 
            UserName = user.NomDeCode,
            ReferenceType = referenceType,
            Reference = referenceNo,
            Comments = comment
        };
        var whsLogTransProd = new Warehouselogtransproduct() {
            Id = whsLogTransProdId,
            LogTransWarehouseId = whsLogTransId,
            ProductId = productAco.PrUnique,
            ProductNumber = productAco.PrNumber,
            Price = Math.Round((decimal)productAco.PrSellingPrice_0_1, 6),
            Cost = Math.Round((decimal)productAco.PrLastCost, 6),
        };
        var whsLogTransProdLoc = new Warehouselogtransproductlocation() { 
            Id = whsLogTransProdLocId,
            LogTransProductId = whsLogTransProdId,
            WarehouseId = warehouse.Id,
            WarehouseCode = warehouse.Code,
            WarehouseLocationId = warehouseLocation.Id,
            WarehouseLocationCode = warehouseLocation.Code,
            Qty = qty
        };
        _servicentreContext.Warehouselogtrans.Add(whsLogTrans);
        _servicentreContext.Warehouselogtransproducts.Add(whsLogTransProd);
        _servicentreContext.Warehouselogtransproductlocations.Add(whsLogTransProdLoc);
        await _servicentreContext.SaveChangesAsync();
    }

    public async Task AddStockFromPurchase(string productNo, int warehouseId, double qty) {
        FormattableString query = $"""
        -----------------------------
        -- Aggregate fields
        -----------------------------
        UPDATE WarehouseProducts SET 
            PurchasedQty -= {qty}
        FROM WarehouseProducts whsProd 
        JOIN Products pr ON pr.Id = whsProd.ProductId 
        WHERE 
            whsProd.WarehouseId = {warehouseId}
            AND pr.ProductNumber = {productNo};
        -----------------------------
        -- Quantity
        -----------------------------
        UPDATE qty SET 
            Qty += ROUND({qty}, 6)
        FROM dbo.Warehouses whs
        JOIN dbo.WarehouseLocations loc ON loc.WarehouseId = whs.Id
        JOIN dbo.WarehouseProducts whsPro ON whsPro.WarehouseId = whs.Id
        JOIN dbo.Products pro ON pro.Id = whsPro.ProductId
        JOIN dbo.WarehouseLocationProductQuantity qty
            ON qty.WarehouseLocationId = loc.Id
            AND qty.WarehouseProductId = whsPro.Id
        WHERE 1=1
            AND pro.ProductNumber = {productNo}
            AND whs.Id = {warehouseId}
            AND loc.IsDefaultLocation = 1
        """;
        await _servicentreContext.Database.ExecuteSqlAsync(query);
    }

    public async Task RemoveStock(IProductInfo product, double qty) => await RemoveStock(product.WarehouseId, product.PartNumber, qty);
    public async Task AddStock(IProductInfo product, double qty) => await AddStock(product.WarehouseId, product.PartNumber, qty);

    public async Task RemoveStock(int warehouseId, string partNumber, double qty) => await AddStock(warehouseId, partNumber, -qty);
    public async Task AddStock(int warehouseId, string partNumber, double qty) {
        FormattableString query = $"""
        UPDATE WarehouseLocationProductQuantity SET 
            Qty += ROUND({qty}, 6)
        FROM WarehouseLocationProductQuantity WLPQ 
        JOIN WarehouseProducts WP ON WLPQ.WarehouseProductId = WP.Id
        JOIN Products P ON WP.ProductId = P.Id
        JOIN WarehouseLocations WL ON WLPQ.WarehouseLocationId = WL.Id
        JOIN Warehouses W ON WL.WarehouseId = W.Id
        WHERE 
            WP.WarehouseId = {warehouseId}
            AND P.ProductNumber = {partNumber}
        """;
        await _servicentreContext.Database.ExecuteSqlAsync(query);
    }
}
