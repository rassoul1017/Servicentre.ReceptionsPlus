using Microsoft.AspNetCore.Components;
using MudBlazor;
using Servicentre.Database;
using Servicentre.ReceptionsPlus.App.Components.Dialogs;
using Servicentre.ReceptionsPlus.App.Database;
using Servicentre.ReceptionsPlus.App.Models;
using Servicentre.ReceptionsPlus.App.Services;

namespace Servicentre.ReceptionsPlus.App.Components;
public partial class RestocksList {
    private List<RestockHeader> _headers = new ();
    private bool _isLoading;
    private string? _searchString;
    private List<Warehouse> _warehouses = new List<Warehouse>();
    private bool _selectAllChecked;
    private RestockHeader _selectedHeader;
    private RestockHeader SelectedHeader {
        get => _selectedHeader;
        set {
            if (value is null) _lines = new();
            else _lines = value.Lines.Select(x => new SelectableItem<RestockLine>(x)).ToList();
            _selectedHeader = value;
        }
    }
    private List<SelectableItem<RestockLine>> _lines = new();
    private IEnumerable<RestockLine> SelectedLines => _lines.Where(x => x.Selected).Select(x => x.Item) ?? Enumerable.Empty<RestockLine>();

    [Inject] SessionTracker SessionTracker { get; set; }
    [Inject] ChronometerService ChronoHelper { get; set; }
    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] IDialogService DialogService { get; set; }
    [Inject] ILogger<RestocksList> Logger { get; set; }
    [Inject] IServiceProvider ServiceProvider { get; set; }
    [CascadingParameter] TrackingInfo TrackingInfo { get; set; }

    private Func<RestockHeader, bool> QuickFilter => (x) =>
        string.IsNullOrWhiteSpace(_searchString)
        || x.Number.Contains(_searchString, StringComparison.OrdinalIgnoreCase)
        || x.AssemblyOrderProductNo.Contains(_searchString, StringComparison.OrdinalIgnoreCase);

    private void SelectAllLines() => ToggleAllLines(true);
    private void ToggleAllLines(bool selected) {
        _selectAllChecked = selected;
        if (_lines is null) return;
        foreach (var line in _lines) {
            line.Selected = selected;
        }
    }

    async Task ToggleSelectedHeader(RestockHeader header) {
        _selectAllChecked = false;
        var newHeader = await RefreshHeader(header);
        if (SelectedHeader is null || SelectedHeader.Number != newHeader.Number)
            SelectedHeader = newHeader;
        else SelectedHeader = null;
        StateHasChanged();
    }

    async Task ToggleSelectedLine(SelectableItem<RestockLine> line) {
        line.Selected = !line.Selected;
    }

    async Task<RestockHeader> RefreshHeader(RestockHeader oldHeader) {
        using var scope = ServiceProvider.CreateScope();
        var restockService = scope.ServiceProvider.GetRequiredService<RestockService>();
        var results = await restockService.GetAssemblyOrders(oldHeader.Number);
        var newHeader = results.FirstOrDefault();
        var idx = _headers.FindIndex(x => x.Number == oldHeader.Number);
        if (idx >= 0) {
            if (newHeader is null) _headers.RemoveAt(idx);
            else _headers[idx] = newHeader;
        }
        if (SelectedHeader == oldHeader)
            SelectedHeader = newHeader;
        return newHeader;
    }

    async Task<RestockLine> RefreshLine(RestockLine oldLine) {
        using var scope = ServiceProvider.CreateScope();
        var restockService = scope.ServiceProvider.GetRequiredService<RestockService>();
        var newLine = await restockService.GetAssemblyOrderLine(oldLine.ReferenceEntryId);
        var idx = SelectedHeader.Lines.FindIndex(x => x.ReferenceEntryId == oldLine.ReferenceEntryId);
        SelectedHeader.Lines[idx] = newLine;
        return newLine;
    }

    protected override async Task OnInitializedAsync() {
        try {
            _isLoading = true;
            using var scope = ServiceProvider.CreateScope();
            var warehouseService = scope.ServiceProvider.GetRequiredService<WarehouseService>();
            var restockService = scope.ServiceProvider.GetRequiredService<RestockService>();
            _headers = await restockService.GetAssemblyOrders();
            _warehouses = await warehouseService.GetWarehouses();
        }
        catch (Exception ex) {
            Snackbar.Add($"Une erreur est survenue lors du chargement de la page: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error initializing page");
        }
        finally {
            _isLoading = false;
        }
    }

    private async Task RestockSelectedLines() {
        if (_isLoading) return;
        try {
            _isLoading = true;
            await Restock(SelectedHeader, SelectedLines);
        }
        finally {
            _isLoading = false;
        }
    }

    private async Task Restock(RestockHeader header, IEnumerable<RestockLine> lines) {
        if (!ChronoHelper.IsRunning) {
            Snackbar.Add("Le Chronomètre n'est pas lancé", Severity.Warning);
            return;
        }
        if (TrackingInfo.MovementId == 0) {
            Snackbar.Add("Veuillez réessayer (le chonomètre est lancé mais pas encore initialisé).", Severity.Warning);
            return;
        }
        if (!lines.Any()) {
            Snackbar.Add("Aucun produit sélectionné", Severity.Warning);
            return;
        }
        if (lines.Any(item => item.QtyToMove > item.QtyProd)) {
            var result = await PromptConfirmationToProceedWithExceededQuantity();
            if (result.Canceled) {
                return;
            }
        }
        var dialog = await DialogService.ShowAsync<RestockPreviewDialog>("Confirmer", new DialogParameters {
            { nameof(RestockPreviewDialog.Lines), SelectedLines },
            { nameof(RestockPreviewDialog.Header), SelectedHeader },
            { nameof(RestockPreviewDialog.Warehouses), _warehouses },
        });
        var dialogResult = await dialog.Result;
        if (dialogResult.Canceled) return;
        try {
            using var scope = ServiceProvider.CreateScope();
            var restockService = scope.ServiceProvider.GetRequiredService<RestockService>();
            var results = new List<(RestockLine Line, OperationResult Result)>();
            foreach (var line in lines.ToList()) {
                var updatedLine = await restockService.GetAssemblyOrderLine(line.ReferenceEntryId);
                updatedLine = updatedLine with { 
                    QtyToMove = line.QtyToMove,
                    WarehouseId = line.WarehouseId
                };
                if (updatedLine != line) {
                    results.Add((line, new OperationResult(success: false, message: "La ligne a changé depuis sa sélection et va être mise à jour automatiquement")));
                    continue;
                }
                // --
                var result = await restockService.ProcessRestock(TrackingInfo.Username, header, line);
                results.Add((line, result));
                if (result.Success) {
                    await SessionTracker.AddTrace(TrackingInfo, line, KnownActionType.RestockOA, Database.KnownReferenceType.OA);
                }
            }
            foreach (var x in results) { 
                Snackbar.Add(
                    new MarkupString($"{x.Line.PartNumber}: {x.Result.Message}"), 
                    severity: x.Result.Success ? Severity.Success : Severity.Error
                );
            }
            await ShowPrintLabelDialog(
                results
                    .Where(x => x.Result.Success)
                    .Select(x => x.Line)
                    .ToList<ProductInfo>()
            );
        }
        catch (Exception ex) {
            Snackbar.Add($"Une erreur est survenue: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error during restocking");
        }
        finally {
            await RefreshHeader(header);
        }
    }

    // --

    private async Task<DialogResult> PromptConfirmationToProceedWithExceededQuantity() {
        var parameters = new DialogParameters {
                { nameof(ValidationDialog.Title), "Confirmer la remise en stock" },
                {
                    nameof(ValidationDialog.Content),
                    new RenderFragment(builder => {
                        builder.AddContent(0, $"Vous tentez de remettre en stock une quantité plus grande que ce qui a été saisie.");
                        builder.AddContent(1, $"{Environment.NewLine}Voulez-vous quand même procéder?");
                    })
                },
                { nameof(ValidationDialog.ConfirmButtonText), "Continuer" },
                { nameof(ValidationDialog.CancelButtonText), "Annuler" },
                { nameof(ValidationDialog.Severity), Severity.Warning }
            };
        var options = new DialogOptions { CloseOnEscapeKey = true };
        var dialog = DialogService.Show<ValidationDialog>("Confirmer", parameters, options);
        return await dialog.Result;
    }

    private async Task ShowPrintLabelDialog(List<ProductInfo> products) {
        var parameters = new DialogParameters {
            { nameof(PrintLabelDialog.Products), products },
        };
        await DialogService.Show<PrintRestockReportDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true }).Result;
    }

    private async Task<bool> ShowConfirmDialog(string message) {
        var parameters = new DialogParameters {
            { nameof(ValidationDialog.Title), "Confirmer la remise en stock" },
            { nameof(ValidationDialog.Content), new RenderFragment(builder => { builder.AddContent(0, message); }) },
            { nameof(ValidationDialog.ConfirmButtonText), "Continuer" },
            { nameof(ValidationDialog.CancelButtonText), "Annuler" },
            { nameof(ValidationDialog.Severity), Severity.Warning }
        };
        var dialogRef = DialogService.Show<ValidationDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true });
        var result = await dialogRef.Result;
        return !result.Canceled;
    }
}
