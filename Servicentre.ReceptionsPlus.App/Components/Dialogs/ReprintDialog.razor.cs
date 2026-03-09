using Microsoft.AspNetCore.Components;
using Microsoft.IdentityModel.Tokens;
using Microsoft.JSInterop;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Database;
using Servicentre.ReceptionsPlus.App.Services;

namespace Servicentre.ReceptionsPlus.App.Components.Dialogs;
public partial class ReprintDialog {
    private bool _isLoading { get; set; } = false;
    private bool _isPrintingLabel { get; set; } = false;
    private bool _isPrintingReportBac { get; set; } = false;
    private string ReferenceNo => InventoryMovementDetail.KnownActionId switch {
        KnownActionType.ReceptionOA or
        KnownActionType.ReceptionAppel => InventoryMovementDetail.Destination,
        KnownActionType.ReceptionInterne => "Inventaire",
        KnownActionType.CollectOA or
        KnownActionType.CollectAppel or
        KnownActionType.RestockOA or
        KnownActionType.RestockAppel => InventoryMovementDetail.ReferenceNo,
        _ => string.Empty
    };
    private string ReferenceTypeText => InventoryMovementDetail.KnownReferenceTypeId switch {
        Database.KnownReferenceType.OA => "Ordre d'assemblage",
        Database.KnownReferenceType.Appel => "Appel",
        _ => string.Empty
    };
    private void HandleClose() => MudDialog.Close();

    [CascadingParameter] IMudDialogInstance MudDialog { get; set; }
    [Parameter] public InventoryMovementDetail InventoryMovementDetail { get; set; }

    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] ReportService ReportService { get; set; }
    [Inject] IJSRuntime JSRuntime { get; set; }
    [Inject] IServiceProvider ServiceProvider { get; set; }
    [Inject] ILogger<ReprintDialog> Logger { get; set; }

    private async Task CopyReferenceNumber() {
        await JSRuntime.InvokeVoidAsync("copyToClipboard", InventoryMovementDetail.ReferenceNo);
        Snackbar.Add("Numéro de référence copié dans le presse-papiers", Severity.Success);
    }

    private async Task PrintLabel() {
        _isLoading = true;
        _isPrintingLabel = true;
        try {
            using var scope = ServiceProvider.CreateScope();
            var receptionReprintService = scope.ServiceProvider.GetRequiredService<ReprintService>();
            var product = await receptionReprintService.GetProductInfo(InventoryMovementDetail.ProductNumber);
            if (product is null) {
                throw new Exception($"Le produit spécifié {InventoryMovementDetail.ProductNumber} n'a pas été trouvé dans l'inventaire");
            }
            if (string.IsNullOrWhiteSpace(ReferenceNo)) {
                throw new Exception("L'entrée n'est pas associée à une entité");
            }
            await ReportService.PrintLabelAsync(
                ReferenceNo,
                product.PartNumber,
                product.Location,
                product.Qty,
                product.Unit,
                copies: 1
            );
            Snackbar.Add($"Étiquette envoyée à l'imprimante", Severity.Info);
        }
        catch (Exception ex) {
            Snackbar.Add($"Erreur lors de l'impression : {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error printing label");
        }
        finally {
            _isPrintingLabel = false;
            _isLoading = false;
            StateHasChanged();
        }
    }

    private async Task PrintReportLabel() {
        _isLoading = true;
        _isPrintingReportBac = true;
        try {
            using var scope = ServiceProvider.CreateScope();
            var receptionReprintService = scope.ServiceProvider.GetRequiredService<ReprintService>();
            var header = InventoryMovementDetail.KnownActionId switch {
                KnownActionType.ReceptionOA
                or KnownActionType.CollectOA => await receptionReprintService.GetAssemblyOrderHeader(InventoryMovementDetail.Destination),
                KnownActionType.ReceptionAppel
                or KnownActionType.CollectAppel => await receptionReprintService.GetCallHeader(InventoryMovementDetail.Destination),
                KnownActionType.RestockOA
                or KnownActionType.RestockAppel => await receptionReprintService.GetAssemblyOrderHeader(InventoryMovementDetail.ReferenceNo),
                _ => new ReprintService.Header(string.Empty, string.Empty, string.Empty)
            };
            if (header.ClientName.IsNullOrEmpty()
                && header.ProjectDesc.IsNullOrEmpty()
                && header.ProjectManager.IsNullOrEmpty()
                ) {
                throw new Exception("L'entrée n'est pas associée à une entité");
            }
            await ReportService.PrintReportForBacAsync(
                referenceNumber: InventoryMovementDetail.ReferenceNo,
                description: header.ProjectDesc,
                clientName: header.ClientName,
                managerName: header.ProjectManager,
                copies: 1
            );
            Snackbar.Add($"Rapport de Bac envoyée à l'imprimante", Severity.Info);
        }
        catch (Exception ex) {
            Snackbar.Add($"Erreur lors de l'impression : {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error printing report");
        }
        finally {
            _isPrintingReportBac = false;
            _isLoading = false;
            StateHasChanged();
        }
    }
}
