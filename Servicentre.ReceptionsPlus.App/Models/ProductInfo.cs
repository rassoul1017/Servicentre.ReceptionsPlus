namespace Servicentre.ReceptionsPlus.App;

public interface IProductInfo {
    /// <summary>
    /// AssemblyOrder or Call number.
    /// </summary>
    public string? ReferenceNo { get; set; }

    /// <summary>
    /// 0=Inventory, 1=OA, 2=Call
    /// </summary>
    public int ReferenceType { get; set; }

    public KnownReferenceType KnownReferenceType => (KnownReferenceType)ReferenceType;

    /// <summary>
    /// OrdreAssemblageDetails.NoSeq_oad | APPEL_PIECE.NOP
    /// </summary>
    public int ReferenceEntryId { get; set; }

    /// <summary>
    /// Product Number
    /// </summary>
    public string PartNumber { get; set; }
    public string SupplierPartNumber { get; set; }

    /// <summary>
    /// Product Description
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Part Location Ex: K1A
    /// </summary>
    public string Location { get; set; }

    /// <summary>
    /// Part WareHouse Id ( the warehouse its from* )
    /// </summary>
    public int WarehouseId { get; set; }

    /// <summary>
    /// Product's quantity to move around, used in operations such as a restock or a placement in a storage container
    /// </summary>
    public double QtyToMove { get; set; }

    /// <summary>
    /// Product Unit Code Ex: Unité, Rouleaux de X
    /// </summary>
    public string Unit { get; set; }
}

public record ProductInfo : IProductInfo {
    public string? ReferenceNo { get; set; }
    public int ReferenceType { get; set; }
    public KnownReferenceType KnownReferenceType => (KnownReferenceType)ReferenceType;
    public int ReferenceEntryId { get; set; }
    public string PartNumber { get; set; }
    public string SupplierPartNumber { get; set; }
    public string Description { get; set; }
    public string Location { get; set; }
    public int WarehouseId { get; set; }
    public string Unit { get; set; }
    public double QtyToMove { get; set; }
}

public record PurchaseOrderLine : ProductInfo {
    public string PoNo { get; set; } // FK to purchaseOrder
    public int PoReceivableOffset { get; set; } // FK to purchaseOrder
    public int LineNumber { get; set; }
    public DateTime? DateReception { get; set; }
    public double QtyPurchased { get; set; }
    public double QtyRcvd { get; set; }
    public int? OaStatus { get; set; }
    public KnownOaStatus? KnownOaStatus => (KnownOaStatus?)OaStatus;
}

public record CollectLine : ProductInfo {
    public double QtyPurchased { get; set; }
    public double Qty { get; set; }
    public double QtyProd { get; set; }
    public double QtyRes { get; set; }
    public double QtyRcvd { get; set; }

    /// <summary>
    /// If the product should be picked Up in collect or not.
    /// </summary>
    public bool? DontPickup { get; set; }
}

public record RestockLine : ProductInfo {
    /// <summary>
    /// Required quantity in OA
    /// </summary>
    public double Qty { get; set; }
    /// <summary>
    /// Produced/picked quantity in OA
    /// </summary>
    public double QtyProd { get; set; }
    /// <summary>
    /// Used in restocks, used to higligh a row if the part has a min >= 1
    /// </summary>
    public bool? HasMin { get; set; }
}

public enum KnownReferenceType { 
    Inventaire = 0,
    OrdreAssemblage = 1,
    Appel = 2
}

public enum KnownOaStatus {
    Enattente = 0,
    PreProduction = 1,
    Production = 2,
    Arrete = 3,
    Termine = 4,
}