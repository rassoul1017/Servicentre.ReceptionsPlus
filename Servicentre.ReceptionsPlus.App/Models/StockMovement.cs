using System.ComponentModel.DataAnnotations.Schema;

namespace Servicentre.ReceptionsPlus.App;

public interface IStockMovement {
    public string Number { get; set; }
    public string AssemblyOrderProductNo { get; set; }
    public string Description { get; set; }
    public double QtyToProduce { get; set; }
    public double QtyProduced { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime ShippingDate { get; set; }
    public int Status { get; set; }
    public int Priorite { get; set; }
    public int Strategie { get; set; }
    public double SumMinutesHumainesPrevu { get; set; }
    public double SumMinutesMachinesPrevu { get; set; }
    public double SumMinutesHumainesReel { get; set; }
    public double SumMinutesMachinesReel { get; set; }
    public string Entrepot { get; set; }
    public IReadOnlySet<IProductInfo> Lines { get; }
}

public class CollectHeader: IStockMovement {
    public string Number { get; set; }
    public string AssemblyOrderProductNo { get; set; }
    public string Description { get; set; }
    public double QtyToProduce { get; set; }
    public double QtyProduced { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime ShippingDate { get; set; }
    public int Status { get; set; }
    public int Priorite { get; set; }
    public int Strategie { get; set; }
    public double SumMinutesHumainesPrevu { get; set; }
    public double SumMinutesMachinesPrevu { get; set; }
    public double SumMinutesHumainesReel { get; set; }
    public double SumMinutesMachinesReel { get; set; }
    public string Entrepot { get; set; }
    [NotMapped]
    public List<CollectLine> Lines { get; set; } = new List<CollectLine>();
    IReadOnlySet<IProductInfo> IStockMovement.Lines => (IReadOnlySet<IProductInfo>)Lines;
}

public class RestockHeader : IStockMovement {
    public string Number { get; set; }
    public string AssemblyOrderProductNo { get; set; }
    public string Description { get; set; }
    public double QtyToProduce { get; set; }
    public double QtyProduced { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime ShippingDate { get; set; }
    public int Status { get; set; }
    public int Priorite { get; set; }
    public int Strategie { get; set; }
    public double SumMinutesHumainesPrevu { get; set; }
    public double SumMinutesMachinesPrevu { get; set; }
    public double SumMinutesHumainesReel { get; set; }
    public double SumMinutesMachinesReel { get; set; }
    public string Entrepot { get; set; }
    [NotMapped]
    public List<RestockLine> Lines { get; set; } = new List<RestockLine>();
    IReadOnlySet<IProductInfo> IStockMovement.Lines => (IReadOnlySet<IProductInfo>)Lines;
}