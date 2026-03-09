using Microsoft.AspNetCore.Components;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Services;

namespace Servicentre.ReceptionsPlus.App.Components.Dialogs;
public partial class PrintRestockReportDialog {
    private bool _isLoading { get; set; } = false;
    public int Qty { get; set; } = 1;
    public IReadOnlyCollection<ProductInfo> SelectedProducts { get; set; } = new List<ProductInfo>();

    [Parameter] public Severity Severity { get; set; } = Severity.Info;
    [Parameter] public string Title { get; set; }
    [Parameter] public List<ProductInfo> Products { get; set; }
    [Parameter] public string ConfirmButtonText { get; set; } = "Imprimer";
    [Parameter] public string CancelButtonText { get; set; } = "Annuler";
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; }
    [Inject] ILogger<PrintRestockReportDialog> Logger { get; set; }

    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] ReportService PrintHelper { get; set; }

    protected override void OnParametersSet() {
        base.OnParametersSet();
        //SelectAll();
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
            await PrintHelper.PrintRestockReportAsync(SelectedProducts.ToList(), copies: Qty);
            Snackbar.Add($"Impression terminée", Severity.Info);
            MudDialog.Close(DialogResult.Ok(true));
        }
        catch (Exception ex) {
            Snackbar.Add($"Erreur lors de l'impression: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Printing error");
        }
        finally {
            _isLoading = false;
            StateHasChanged();
        }
    }
}
