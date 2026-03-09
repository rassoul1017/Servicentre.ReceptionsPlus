namespace Servicentre.ReceptionsPlus.App.Database;

public partial class InventoryMovementDetail {
    public int Id { get; set; }

    public int MovementId { get; set; }

    public int ActionId { get; set; }
    public KnownActionType KnownActionId => (KnownActionType) ActionId;

    public string ReferenceNo { get; set; } = null!;

    public int ReferenceTypeId { get; set; }
    public KnownReferenceType KnownReferenceTypeId => (KnownReferenceType)ReferenceTypeId;

    public string ProductNumber { get; set; } = null!;

    public string SupplierProductNumber { get; set; } = null!;

    public string ProductDescription { get; set; } = null!;

    public decimal Qty { get; set; }

    public int? OriginId { get; set; }

    public string Origin { get; set; } = null!;

    public int? DestinationId { get; set; }

    public string Destination { get; set; } = null!;

    public virtual MovementAction Action { get; set; } = null!;

    public virtual InventoryMovement Movement { get; set; } = null!;

    public virtual MovementReferenceType ReferenceType { get; set; } = null!;
}

public enum KnownActionType {
    ReceptionInterne = 1,
    ReceptionOA = 2,
    ReceptionAppel = 3,
    RestockOA = 4,
    RestockAppel = 5,
    CollectOA = 6,
    CollectAppel = 7
}

public enum KnownReferenceType {
    PO = 1,
    OA = 2,
    Appel = 3
}