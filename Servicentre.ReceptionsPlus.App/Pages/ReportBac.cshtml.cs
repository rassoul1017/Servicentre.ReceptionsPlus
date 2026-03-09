using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Servicentre.ReceptionsPlus.App.Pages;

[IgnoreAntiforgeryToken(Order = 1001)]
public class ReportBacModel : PageModel {
    public string ReferenceNumber { get; private set; }
    public string Description { get; private set; }
    public string ClientName { get; private set; }
    public string ManagerName { get; private set; }
    public bool Landscape { get; set; }

    /// <summary>
    /// Preview report
    /// </summary>
    public void OnGet(
        [FromQuery] string referenceNumber,
        [FromQuery] string description,
        [FromQuery] string clientName,
        [FromQuery] string managerName,
        [FromQuery] bool landscape = false
    ) {
        ReferenceNumber = referenceNumber;
        Description = description;
        ClientName = clientName;
        ManagerName = managerName;
        Landscape = landscape;
    }
}
