namespace Servicentre.ReceptionsPlus.App.Database;

public partial class InventoryMovement
{
    public int Id { get; set; }

    public int SessionId { get; set; }

    public TimeOnly? Time { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public virtual ICollection<InventoryMovementDetail> InventoryMovementDetails { get; set; } = new List<InventoryMovementDetail>();

    public virtual UserSession Session { get; set; } = null!;
}
