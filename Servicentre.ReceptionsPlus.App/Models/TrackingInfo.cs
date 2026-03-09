using System.Collections.ObjectModel;

namespace Servicentre.ReceptionsPlus.App.Models; 
public class TrackingInfo {
    public int MovementId { get; init; } = 0;
    public string Username { get; init; } = "";
    public ReadOnlyCollection<string> Traces { get; init; } = new List<string>().AsReadOnly();
}
