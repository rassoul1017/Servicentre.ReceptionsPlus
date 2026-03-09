using System.ComponentModel.DataAnnotations.Schema;

namespace Servicentre.ReceptionsPlus.App;

public record PurchaseOrderKey(string Number, int ReceivableOffset);
public class PurchaseOrder {
    /// <summary>
    /// Purchase order number (aka. Invoice.InInvoiceNumber)
    /// </summary>
    public string Number { get; set; } // PK
    public int InvoiceType { get; set; } // PK
    public int ReceivableOffset { get; set; } // PK
    public string SupplierName { get; set; }
    /// <summary>
    /// Supplier name saved in the invoice header.
    /// </summary>
    public string Name { get; set; }
    public DateTime Date { get; set; }
    public string ShipName { get; set; }
    public int LineCount { get; set; }
    [NotMapped]
    public List<PurchaseOrderLine>? Lines { get; set; } = new List<PurchaseOrderLine>();
}