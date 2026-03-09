using Microsoft.AspNetCore.Components;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Services;

namespace Servicentre.ReceptionsPlus.App.Components.Dialogs;
public partial class PrintReportDialog {
    private List<ReferenceInfo> _references { get; set; } = new List<ReferenceInfo>();
    private bool _isLoading { get; set; } = false;
    public IReadOnlyCollection<ReferenceInfo> SelectedReferences { get; set; } = new List<ReferenceInfo>();
    public int Qty { get; set; } = 1;

    [Parameter] public Severity Severity { get; set; } = Severity.Info;
    [Parameter] public string Title { get; set; }
    [Parameter] public string ConfirmButtonText { get; set; } = "Imprimer";
    [Parameter] public string CancelButtonText { get; set; } = "Annuler";
    [Parameter] public List<ProductInfo> Products { get; set; }
    [CascadingParameter] private IMudDialogInstance MudDialog { get; set; }
    
    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] ReportService ReportService { get; set; }
    [Inject] ReprintService ReceptionReprintService { get; set; }
    [Inject] ILogger<PrintReportDialog> Logger { get; set; }
    
    public class ReferenceInfo {
        public string ReferenceNumber { get; set; }
        public int ReferenceType { get; set; } // Can be "AssemblyOrder" or "Call"
    }

    protected override async Task OnInitializedAsync() {
        foreach (var product in Products) {
            if (!string.IsNullOrEmpty(product.ReferenceNo)) {
                _references.Add(new ReferenceInfo {
                    ReferenceNumber = product.ReferenceNo,
                    ReferenceType = (int)product.ReferenceType
                });
            }
        }
        await base.OnInitializedAsync();
    }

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
    private void SelectAll() => SelectedReferences = new List<ReferenceInfo>(_references);
    private async void Confirm() {
        _isLoading = true;
        try {
            if (SelectedReferences.Count == 0) {
                Snackbar.Add($"Aucune sélection", Severity.Warning);
                return;
            }
            var error = false;
            foreach (var reference in SelectedReferences) {
                try {
                    var header = reference.ReferenceType switch {
                        1 => await ReceptionReprintService.GetAssemblyOrderHeader(reference.ReferenceNumber),
                        2 => await ReceptionReprintService.GetCallHeader(reference.ReferenceNumber),
                        _ => new ReprintService.Header(string.Empty, string.Empty, string.Empty)
                    };
                    if (!string.IsNullOrEmpty(header.ProjectManager)
                        && !string.IsNullOrEmpty(header.ClientName)
                        && !string.IsNullOrEmpty(header.ProjectDesc)
                        ) {
                        await ReportService.PrintReportForBacAsync(
                            referenceNumber: reference.ReferenceNumber,
                            description: header.ProjectDesc,
                            clientName: header.ClientName,
                            managerName: header.ProjectManager,
                            copies: Qty
                        );
                    }
                }
                catch (Exception ex) {
                    Snackbar.Add($"Erreur lors de l'impression de {reference.ReferenceNumber} : {ex.Message}", Severity.Error);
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
