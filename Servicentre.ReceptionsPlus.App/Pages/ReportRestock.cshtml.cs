using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Servicentre.ReceptionsPlus.App.Pages;

[IgnoreAntiforgeryToken(Order = 1001)]
public class ReportRestockModel : PageModel {
    public List<ProductInfo> Products { get; private set; } = new List<ProductInfo>();

    /// <summary>
    /// Preview report
    /// </summary>
    public void OnGet(
        [FromQuery] string location,
        [FromQuery] string partNumber,
        [FromQuery] string description,
        [FromQuery] string referenceNo,
        [FromQuery] int qty
    ) {
        var product = new ProductInfo() {
            Location = location,
            PartNumber = partNumber,
            Description = description,
            ReferenceNo = referenceNo,
            QtyToMove = qty
        };
        Products = new List<ProductInfo> { product };
    }
    public void OnPost([FromBody] List<ProductInfo> products) { Products = products; }
}
