USE Newco;
DECLARE @OaNo nvarchar(100) = 'DEV';
DECLARE @PrNumber nvarchar(100) = 'GL-MT2500';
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