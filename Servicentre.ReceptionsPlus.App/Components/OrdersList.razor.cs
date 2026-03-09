using Microsoft.AspNetCore.Components;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Components.Dialogs;
using Servicentre.ReceptionsPlus.App.Services;
using Microsoft.IdentityModel.Tokens;
using Servicentre.Database;
using Servicentre.ReceptionsPlus.App.Models;

namespace Servicentre.ReceptionsPlus.App.Components;
public partial class OrdersList {
    private List<PurchaseOrder> _headers = new();
    private bool _isLoading;
    private string _searchString;
    private List<Warehouse> _warehouses = new();
    private bool _selectAllChecked;
    private PurchaseOrder _selectedHeader;
    private PurchaseOrder SelectedHeader {
        get => _selectedHeader;
        set {
            if (value is null) _lines = new();
            else _lines = value.Lines.Select(x => new SelectableItem<PurchaseOrderLine>(x)).ToList();
            _selectedHeader = value;
        }
    }
    private List<SelectableItem<PurchaseOrderLine>> _lines = new();
    private IEnumerable<PurchaseOrderLine> SelectedLines => _lines.Where(x => x.Selected).Select(x => x.Item) ?? Enumerable.Empty<PurchaseOrderLine>();

    [Inject] SessionTracker SessionTracker { get; set; }
    [Inject] ChronometerService ChronoHelper { get; set; }
    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] IDialogService DialogService { get; set; }
    [Inject] ILogger<OrdersList> Logger { get; set; }
    [Inject] IServiceProvider ServiceProvider { get; set; }
    [CascadingParameter] TrackingInfo TrackingInfo { get; set; }


    private Func<PurchaseOrder, bool> QuickFilter => (x) =>
        string.IsNullOrWhiteSpace(_searchString)
        || x.Number.Contains(_searchString, StringComparison.OrdinalIgnoreCase)
        || x.Name.Contains(_searchString, StringComparison.OrdinalIgnoreCase);

    private void ToggleAllLines(bool selected) {
        _selectAllChecked = selected;
        if (_lines is null) return;
        foreach (var line in _lines) {
            line.Selected = selected;
        }
    }

    async Task ToggleSelectedHeader(PurchaseOrder header) {
        _selectAllChecked = false;
        var newHeader = await RefreshHeader(header);
        if (SelectedHeader is null || SelectedHeader.Number != newHeader.Number)
            SelectedHeader = newHeader;
        else SelectedHeader = null;
        StateHasChanged();
    }

    async Task ToggleSelectedLine(SelectableItem<PurchaseOrderLine> line) {
        line.Selected = !line.Selected;
    }

    async Task<PurchaseOrder> RefreshHeader(PurchaseOrder oldHeader) {
        using var scope = ServiceProvider.CreateScope();
        var receptionService = scope.ServiceProvider.GetRequiredService<ReceptionService>();
        var newHeader = await receptionService.GetPurchaseOrder(oldHeader.Number, oldHeader.ReceivableOffset);
        if (newHeader is not null) {
            newHeader.Lines = await receptionService.GetPurchaseOrderLines(newHeader.Number, newHeader.ReceivableOffset);
        }
        var idx = _headers.FindIndex(x => x.Number == oldHeader.Number && x.ReceivableOffset == oldHeader.ReceivableOffset);
        if (idx >= 0) {
            if (newHeader is null) _headers.RemoveAt(idx);
            else _headers[idx] = newHeader;
        }
        if (SelectedHeader == oldHeader)
            SelectedHeader = newHeader;
        return newHeader;
    }

    protected override async Task OnInitializedAsync() {
        try {
            _isLoading = true;
            using var scope = ServiceProvider.CreateScope();
            var warehouseService = scope.ServiceProvider.GetRequiredService<WarehouseService>();
            var receptionService = scope.ServiceProvider.GetRequiredService<ReceptionService>();
            _headers = await receptionService.GetPurchaseOrders();
            _warehouses = await warehouseService.GetWarehouses();
        }
        catch (Exception ex) {
            Snackbar.Add($"Une erreur non prise en charge est survenue lors du chargement de la page: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error initializing page");
        }
        finally {
            _isLoading = false;
        }
    }

    private async Task ReceptionSelectedLines() {
        if (_isLoading) return;
        try {
            if (!ChronoHelper.IsRunning) {
                Snackbar.Add("Le Chronomètre n'est pas lancé", Severity.Warning);
                return;
            }
            if (TrackingInfo.MovementId == 0) {
                Snackbar.Add("Veuillez réessayer (le chonomètre est lancé mais pas encore initialisé).", Severity.Warning);
                return;
            }
            if (!SelectedLines.Any()) {
                Snackbar.Add("Aucun produit n'est sélectionné", Severity.Warning);
                return;
            }
            if (SelectedLines.Any(item => item.QtyToMove > (item.QtyPurchased - item.QtyRcvd))) {
                if (!await ConfirmReceptionDialog("Vous tentez de réceptionner plus d'articles que nécessaire ?")) {
                    return;
                }
            }
            var dialog = await DialogService.ShowAsync<ReceptionPreviewDialog>(
                "Confirmer", 
                new DialogParameters { 
                    { nameof(ReceptionPreviewDialog.Lines), SelectedLines } 
                }
            );
            var dialogResult = await dialog.Result;
            if (dialogResult.Canceled) return;

            _isLoading = true;
            await Reception(SelectedHeader, SelectedLines);
        }
        finally { 
            _isLoading = false;
        }
    }

    private async Task Reception(PurchaseOrder header, IEnumerable<PurchaseOrderLine> lines) {
        try {
            using var scope = ServiceProvider.CreateScope();
            var receptionService = scope.ServiceProvider.GetRequiredService<ReceptionService>();
            var results = new List<(PurchaseOrderLine Line, OperationResult Result)>();
            foreach (var line in lines.ToList()) {
                var updatedLine = await receptionService.GetPurchaseOrderLine(line.PoNo, line.PoReceivableOffset, line.LineNumber);
                updatedLine = updatedLine with { 
                    QtyToMove = line.QtyToMove,
                    WarehouseId = line.WarehouseId
                };
                if (updatedLine != line) { 
                    results.Add((line, new OperationResult(success:false, message:"La ligne a changé depuis sa sélection et va être mise à jour automatiquement")));
                    continue;
                }
                // --
                var result = await receptionService.ProcessReception(TrackingInfo.Username, header, line);
                results.Add((line, result));
                if (result.Success) {
                    await SessionTracker.AddTrace(TrackingInfo, line);
                }
            }
            foreach (var x in results) {
                Snackbar.Add(
                    new MarkupString($"{x.Line.PartNumber}: {x.Result.Message}"),
                    severity: x.Result.Success ? Severity.Success : Severity.Error
                );
            }
            await ShowPrintDialogs(
                results
                    .Where(x => x.Result.Success)
                    .Select(x => x.Line)
                    .ToList<ProductInfo>()
            );
        }
        catch (Exception ex) {
            Snackbar.Add($"Une erreur s'est produite lors de la réception: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error receptioning selected products");
        }
        finally {
            await RefreshHeader(header);
        }
    }

    private async Task<bool> ConfirmReceptionDialog(string message) {
        var parameters = new DialogParameters {
            { nameof(ValidationDialog.Title), "Confirmer la réception" },
            { nameof(ValidationDialog.Content), new RenderFragment(builder => { builder.AddContent(0, message); }) },
            { nameof(ValidationDialog.ConfirmButtonText), "Continuer" },
            { nameof(ValidationDialog.CancelButtonText), "Annuler" },
            { nameof(ValidationDialog.Severity), Severity.Warning }
        };
        var dialogRef = DialogService.Show<ValidationDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true });
        var result = await dialogRef.Result;
        return !result.Canceled;
    }

    private async Task ShowPrintDialogs(List<ProductInfo> products) {
        await ShowPrintLabelDialog(products);
        if (products.Any(x => !x.ReferenceNo.IsNullOrEmpty())) {
            await ShowPrintReportDialog(products);
        }
    }

    private async Task ShowPrintLabelDialog(List<ProductInfo> products) {
        var parameters = new DialogParameters {
            { nameof(PrintLabelDialog.Products), products },
        };
        await DialogService.Show<PrintLabelDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true }).Result;
    }

    private async Task ShowPrintReportDialog(List<ProductInfo> products) {
        var parameters = new DialogParameters {
            { nameof(PrintReportDialog.Products), products },
        };
        await DialogService.Show<PrintReportDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true }).Result;
    }
}
