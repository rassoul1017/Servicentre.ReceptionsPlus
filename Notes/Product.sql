USE Newco;
DECLARE @OaNo nvarchar(100) = 'DEV';
DECLARE @PrNumber nvarchar(100) = '0514500000';

----------------------
-- Acomba - Inventory
----------------------
select 
    pr.PrNumber,
    pr.PrQtyOnHand,
    pr.PrQtyBidded,
    pr.PrQtyOrdered,
    pr.PrQtyReserved,
    pr.PrQtyPurchasing,
    pr.PrQtyUnderRepair,
    pr.PrDemoQty
from dbo.PRODUITS_ACOMBA pr
where pr.PrNumber = @PrNumber;

----------------------
-- Warehouse
----------------------
-- select 
--     pr.Id,
--     pr.ProductNumber,
--     pr.ProductDescription
-- from dbo.Products pr
-- where pr.ProductNumber = @PrNumber;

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
    trx.TransDateTime,
    trx.UserName,
    Ref = trx.Reference,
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
    -- and cast(trx.TransDateTime as date) = '2021-07-09'
    and pr.ProductNumber = @PrNumber
order by
    trx.id desc
    ;


----------------------
-- Receptions
----------------------
SELECT TOP 2 *
FROM dbo.Receptions rec
LEFT JOIN dbo.Receptions_Items recLine ON recLine.ID_RECEPTION = rec.ID
ORDER BY
    rec.Date_Reception DESC;




----------------------
-- Ordre assemblage
----------------------
SELECT 
    PartNo = oaLine.NoElem_oad,
    Qty = oaLine.Quantite_oad,
    QtyIni = oaLine.QuantiteIni_oad,
    QtyProd = oaLine.QuantiteProd_oad,
    QtyReserve = oaLine.QuantiteRes_oad,
    QtyAchat = oaLine.QuantiteAchat_oad,
    QtyRecue = oaLine.QuantiteRecue_oad,
    ---
    QteProduiteAct_oad,
    QteRequise_ST_oad,
    QteSaisie_ST_oad
FROM dbo.AssemblageOrdreListe oa
JOIN dbo.AssemblageOrdreDetail oaLine ON oaLine.NoOrdreAss_oad = oa.NoOrdreAss_oa
WHERE 1=1
    AND oa.NoOrdreAss_oa = @OaNo
    AND oaLine.NoElem_oad = @PrNumber;


SELECT 
    OA = NoOrdreAss_qte,
    PrNumber = prod.NoElem_qte,
    Date = prod.Date_qte,
    DateCree = prod.DateCree_qte,
    Quantite = prod.Quantite_qte,
    QuantitePro = prod.QuantitePro_qte,
    Coutant = prod.Coutant_qte,
    Unite = prod.Unite_qte,
    Entrepot = prod.Entrepot_qte,
    Auteur = prod.NoAuteur_qte
FROM dbo.AssemblageOrdreListe oa
JOIN dbo.AssemblageOrdreDetail oaLine ON oaLine.NoOrdreAss_oad = oa.NoOrdreAss_oa
JOIN dbo.AssemblageOrdreProduit prod ON prod.NodeIdOad_qte = oaLine.NoSeq_oad
WHERE 1=1
    AND oa.NoOrdreAss_oa = @OaNo
    AND oaLine.NoElem_oad = @PrNumber;