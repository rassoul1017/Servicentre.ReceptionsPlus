using Microsoft.AspNetCore.Components;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Services;

namespace Servicentre.ReceptionsPlus.App.Components.Dialogs;
public partial class PrintLabelDialog {
    private bool _isLoading { get; set; } = false;
    public IReadOnlyCollection<ProductInfo> SelectedProducts { get; set; } = new List<ProductInfo>();
    public int Qty { get; set; } = 1;

    [Parameter] public Severity Severity { get; set; } = Severity.Info;
    [Parameter] public string Title { get; set; }
    [Parameter] public List<ProductInfo> Products { get; set; }
    [Parameter] public string ConfirmButtonText { get; set; } = "Imprimer";
    [Parameter] public string CancelButtonText { get; set; } = "Annuler";
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; }
    
    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] ReportService PrintHelper { get; set; }
    [Inject] ILogger<PrintLabelDialog> Logger { get; set; }

    protected override void OnParametersSet() {
        base.OnParametersSet();
        SelectAll();
    }

    private string Icon => Severity switch {
        Severity.Error => Icons.Material.Filled.Error,
        Severity.Warning => Icons.Material.Filled.Warning,
        Severity.Info => Icons.Material.Filled.Info,
        _ => Icons.Material.Filled.Info
    };

    private Color SeverityColor => Severity switch {
        Severity.Error => Color.Error,
        Severity.Warning => Color.Warning,
        Severity.Info => Color.Info,
        _ => Color.Info
    };

    private void Cancel() => MudDialog.Cancel();
    private void SelectAll() => SelectedProducts = new List<ProductInfo>(Products);
    private async void Confirm() {
        _isLoading = true;
        try {
            if (SelectedProducts.Count == 0) {
                Snackbar.Add($"Aucune sélection", Severity.Warning);
                return;
            }
            var error = false;
            foreach (var product in SelectedProducts) {
                try {
                    await PrintHelper.PrintLabelAsync(
                        product.ReferenceNo ?? "Inventaire",
                        product.PartNumber,
                        product.Location,
                        product.QtyToMove,
                        product.Unit,
                        copies: Qty
                    );
                }
                catch (Exception ex) {
                    Snackbar.Add($"Erreur lors de l'impression pour {product.PartNumber}: {ex.Message}", Severity.Error);
                    Logger.LogError(ex, "Printing error");
                    error = true;
                }
            }
            Snackbar.Add($"Impression terminée", error ? Severity.Warning : Severity.Info);
            MudDialog.Close(DialogResult.Ok(true));
        }
        finally {
            _isLoading = false;
            StateHasChanged();
        }
    }
}
