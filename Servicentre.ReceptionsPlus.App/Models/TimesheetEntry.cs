namespace Servicentre.ReceptionsPlus.App;

public class TimesheetEntry {
    public TimesheetEntryType Type { get; set; }
    public string RefNumber { get; set; }
    public int ActivityId { get; set; }
    public string Comment { get; set; }
    public string ProductNo { get; set; }
    public string Username { get; set; }
    /// <summary>
    /// Time in minutes
    /// </summary>
    public double Time { get; set; }
}

public enum TimesheetEntryType { 
    OA,
    Appel
}