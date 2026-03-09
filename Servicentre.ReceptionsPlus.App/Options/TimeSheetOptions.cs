namespace Servicentre.ReceptionsPlus.App.Options; 
public class TimeSheetOptions {
    public string AssemblyOrderActivity { get; set; }
    public string InternalProject { get; set; }
    public string InternalSubproject { get; set; }
    public string InternalStep { get; set; }
    public string InternalActivity { get; set; }
    public string CategoryForAppelTemps { get; set; }
    public double MinimumWorkHoursPerEntry { get; set; }

    /// <summary>
    /// Number of decimals for hours in the time sheet.
    /// </summary>
    public int HourDecimals { get; set; }
}
