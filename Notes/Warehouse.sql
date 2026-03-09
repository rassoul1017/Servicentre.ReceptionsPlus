USE Newco;
DECLARE @OaNo nvarchar(100) = 'DEV';
DECLARE @PrNumber nvarchar(100) = 'GL-MT2500';
----------------------
-- Warehouse
----------------------
SELECT 
    WhsCode = whs.Code,
    PrNumber = pro.ProductNumber,
    qty.Qty,
    whsPro.BiddedQty,
    whsPro.OpenOrderedQty,
    whsPro.OrderedQty,
    whsPro.PurchasedQty
FROM dbo.Warehouses whs
JOIN dbo.WarehouseLocations loc ON loc.WarehouseId = whs.Id
JOIN dbo.WarehouseProducts whsPro ON whsPro.WarehouseId = whs.Id
JOIN dbo.Products pro ON pro.Id = whsPro.ProductId
JOIN dbo.WarehouseLocationProductQuantity qty
    ON qty.WarehouseLocationId = loc.Id
    AND qty.WarehouseProductId = whsPro.Id
WHERE 1=1
    AND pro.ProductNumber LIKE @PrNumber
----------------------
-- Warehouse - Transaction logs
----------------------
select top 3
    WhsTrxId = trx.Id,
    -- WhsTrxProdId = pr.Id,
    -- WhsTrxProdLocId = loc.Id,
    WhsTrxDate = trx.TransDateTime,
    trx.UserName,
    RefNo = trx.Reference,
    RefType = case trx.ReferenceType
    	when 0 then 'Facture'
        when 1 then 'Bon travail'
        when 2 then 'Entrepot'
        when 3 then 'Ajustement'
        when 4 then 'Reception'
        when 5 then 'Assemblage'
        when 6 then 'Req. Matériel'
        when 7 then 'Retour'
        when 8 then 'Estimation'
        when 9 then 'Logiciel'
        when 10 then 'Req. Entrepot'
        end,
    pr.ProductNumber,
    loc.WarehouseCode,
    loc.Qty,
    pr.Price,
    pr.Cost
from dbo.WAREHOUSELOGTRANS trx
left join dbo.WAREHOUSELOGTRANSPRODUCTS pr on pr.LogTransWarehouseId = trx.id
left join dbo.WAREHOUSELOGTRANSPRODUCTLOCATIONS loc ON loc.LogTransProductId = pr.Id
where 1=1
    -- and trx.ReferenceType = 4
    and cast(trx.TransDateTime as date) = Cast(GetDate() as date)
    and pr.ProductNumber = @PrNumber
order by
    trx.id desc
    ;