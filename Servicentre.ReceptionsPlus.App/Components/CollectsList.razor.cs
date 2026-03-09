using Microsoft.AspNetCore.Components;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Components.Dialogs;
using Servicentre.ReceptionsPlus.App.Services;
using Microsoft.IdentityModel.Tokens;
using Servicentre.ReceptionsPlus.App.Database;
using Servicentre.ReceptionsPlus.App.Models;

namespace Servicentre.ReceptionsPlus.App.Components;

public partial class CollectsList {
    private List<CollectHeader> _headers = new();
    private bool _isLoading;
    private string? _searchString;
    private CollectHeader _selectedHeader;
    private CollectHeader SelectedHeader {
        get => _selectedHeader;
        set {
            if (value is null) _lines = new();
            else _lines = value.Lines.Select(x => new SelectableItem<CollectLine>(x)).ToList();
            _selectedHeader = value;
        }
    }
    private bool _selectAllChecked;
    private List<SelectableItem<CollectLine>> _lines = new();
    private IEnumerable<CollectLine> SelectedLines => _lines.Where(x => x.Selected).Select(x => x.Item) ?? Enumerable.Empty<CollectLine>();

    [Inject] SessionTracker SessionTracker { get; set; }
    [Inject] ChronometerService ChronoHelper { get; set; }
    [Inject] IDialogService DialogService { get; set; }
    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] ILogger<CollectsList> Logger {get; set; }
    [Inject] IServiceProvider ServiceProvider { get; set; }
    [CascadingParameter] TrackingInfo TrackingInfo { get; set; }

    private Func<CollectHeader, bool> QuickFilter => x =>
        string.IsNullOrWhiteSpace(_searchString) ||
        x.Number.Contains(_searchString, StringComparison.OrdinalIgnoreCase) ||
        x.AssemblyOrderProductNo.Contains(_searchString, StringComparison.OrdinalIgnoreCase);

    private void ToggleAllLines(bool selected) {
        _selectAllChecked = selected;
        if (_lines is null) return;
        foreach (var line in _lines) {
            line.Selected = selected;
        }
    }

    async Task ToggleSelectedHeader(CollectHeader header) {
        _selectAllChecked = false;
        var newHeader = await RefreshHeader(header);
        if (SelectedHeader is null || SelectedHeader.Number != newHeader.Number) 
            SelectedHeader = newHeader;
        else SelectedHeader = null;
        StateHasChanged();
    }

    async Task ToggleSelectedLine(SelectableItem<CollectLine> line) {
        line.Selected = !line.Selected;
    }

    async Task<CollectHeader> RefreshHeader(CollectHeader oldHeader) {
        using var scope = ServiceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<CollectService>();
        var results = await service.GetAssemblyOrders(oldHeader.Number);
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

    async Task<CollectLine> RefreshLine(CollectLine oldLine) {
        using var scope = ServiceProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<CollectService>();
        var newLine = await service.GetAssemblyOrderLine(oldLine.ReferenceEntryId);
        var idx = SelectedHeader.Lines.FindIndex(x => x.ReferenceEntryId == oldLine.ReferenceEntryId);
        SelectedHeader.Lines[idx] = newLine;
        return newLine;
    }

    protected override async Task OnInitializedAsync() {
        try {
            _isLoading = true;
            using var scope = ServiceProvider.CreateScope();
            var collectService = scope.ServiceProvider.GetRequiredService<CollectService>();
            _headers = await collectService.GetAssemblyOrders();
        }
        catch (Exception ex) {
            Snackbar.Add($"Une erreur non prise en charge est survenue: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error initializing page");
        }
        finally {
            _isLoading = false;
        }
    }

    // --

    private async Task CollectSelectedLines() {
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
            if (SelectedLines.Any(item => item.QtyToMove > (item.Qty - item.QtyProd))) {
                if (!await ShowConfirmDialog("Vous tentez de collecter plus d'articles que nécessaire ?")) {
                    return;
                }
            }
            var dialog = await DialogService.ShowAsync<CollectPreviewDialog>(
                "Confirmer",
                new DialogParameters {
                    { nameof(CollectPreviewDialog.Lines), SelectedLines },
                    { nameof(CollectPreviewDialog.Header), SelectedHeader }
                }
            );
            var dialogResult = await dialog.Result;
            if (dialogResult.Canceled) return;

            _isLoading = true;
            await Collect(SelectedHeader, SelectedLines);
        }
        finally { 
            _isLoading = false;
        }
    }

    private async Task Collect(CollectHeader header, IEnumerable<CollectLine> lines) {
        try {
            using var scope = ServiceProvider.CreateScope();
            var collectService = scope.ServiceProvider.GetRequiredService<CollectService>();
            var results = new List<(CollectLine Line, OperationResult Result)>();
            foreach (var line in lines.ToList()) {
                var updatedLine = await collectService.GetAssemblyOrderLine(line.ReferenceEntryId);
                updatedLine = updatedLine with { QtyToMove = line.QtyToMove };
                if (updatedLine != line) {
                    results.Add((line, new OperationResult(success: false, message: "La ligne a changé depuis sa sélection et va être mise à jour automatiquement")));
                    continue;
                }
                // --
                var result = await collectService.ProcessCollect(TrackingInfo.Username, header, line);
                results.Add((line, result));
                if (result.Success) {
                    await SessionTracker.AddTrace(TrackingInfo, line, KnownActionType.CollectOA, Database.KnownReferenceType.OA);
                }
            }
            foreach (var x in results) {
                Snackbar.Add(
                    new MarkupString($"{x.Line.PartNumber}: {x.Result.Message}"),
                    severity: x.Result.Success ? Severity.Success : Severity.Error
                );
            }
        }
        catch (Exception ex) {
            Snackbar.Add($"Erreur lors de la collecte: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error collecting selected products");
        }
        finally {
            await RefreshHeader(header);
        }
    }

    // --

    private async Task ShowPrintDialogs(List<ProductInfo> products) {
        await ShowPrintLabelDialog(products);
        if (products.Any(x => !x.ReferenceNo.IsNullOrEmpty())) {
            await ShowPrintReportDialog(products);
        }
    }

    private async Task ShowPrintDialogsForSelectedLines() {
        if (SelectedLines.IsNullOrEmpty()) {
            Snackbar.Add("Aucune ligne sélectionnée", Severity.Warning);
            return;
        }
        await ShowPrintDialogs(SelectedLines.ToList<ProductInfo>());
    }

    private async Task ShowPrintLabelDialog(List<ProductInfo> products) {
        var parameters = new DialogParameters {
            { nameof(PrintLabelDialog.Products), products }
        };
        var diag = await DialogService.ShowAsync<PrintLabelDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true });
        var result = await diag.Result;
    }

    private async Task ShowPrintReportDialog(List<ProductInfo> products) {
        var parameters = new DialogParameters {
            { nameof(PrintReportDialog.Products), products },
        };
        var diag = await DialogService.ShowAsync<PrintReportDialog>("Confirmer", parameters, new DialogOptions { CloseOnEscapeKey = true });
        var result = await diag.Result;
    }

    private async Task<bool> ShowConfirmDialog(string message) {
        var parameters = new DialogParameters {
            { nameof(ValidationDialog.Title), "Confirmer la collecte" },
            { nameof(ValidationDialog.Content), new RenderFragment(builder => builder.AddContent(0, message)) },
            { nameof(ValidationDialog.ConfirmButtonText), "Continuer" },
            { nameof(ValidationDialog.CancelButtonText), "Annuler" },
            { nameof(ValidationDialog.Severity), Severity.Warning }
        };
        var dialogRef = await DialogService.ShowAsync<ValidationDialog>("Confirmer", parameters);
        var result = await dialogRef.Result;
        return !result.Canceled;
    }
}
