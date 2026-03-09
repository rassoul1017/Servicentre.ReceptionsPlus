use nexrun_logistics;
declare @id int;
select top 1 
    @id = mov.id
from dbo.InventoryMovement mov
order by mov.id desc;

select *
from dbo.InventoryMovement mov
where mov.id = @id;

select 
    Act = act.Name,
    Ref = ref.Name,
    movLine.ReferenceNo,
    movLine.ProductDescription,
    movLine.SupplierProductNumber,
    movLine.SupplierProductNumber,
    movLine.Qty
from dbo.InventoryMovement mov
join dbo.InventoryMovementDetail movLine on movLine.MovementId = mov.Id
join dbo.MovementAction act on act.id = movLine.ActionId
join dbo.MovementReferenceType ref on ref.id = movLine.ReferenceTypeId
where mov.Id = @Id
order by movLine.id