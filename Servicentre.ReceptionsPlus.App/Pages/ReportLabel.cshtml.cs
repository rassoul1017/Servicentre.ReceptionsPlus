using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Servicentre.ReceptionsPlus.App.Pages;
/// <summary>
/// Label report implemented as a Razor Page.
/// </summary>
[IgnoreAntiforgeryToken(Order = 1001)]
public class ReportLabelModel : PageModel {
    public static float PageWidth => 4F; // Inches
    public static float PageHeight => 2F; // Inches

    public string ReferenceNo { get; set; }
    public string ProductNo { get; set; }
    public string Location { get; set; }
    public double Qty { get; set; }
    public string UnitOfMeasure { get; set; }
    public string QtyWithUnits => $"{Qty} {UnitOfMeasure}";

    /// <summary>
    /// Preview report
    /// </summary>
    public void OnGet(
        [FromQuery] string referenceNo,
        [FromQuery] string productNo,
        [FromQuery] string location,
        [FromQuery] double qty,
        [FromQuery] string unitOfMeasure
    ) {
        ReferenceNo = referenceNo;
        ProductNo = productNo;
        Location = location;
        Qty = qty;
        UnitOfMeasure = unitOfMeasure;
    }
}
