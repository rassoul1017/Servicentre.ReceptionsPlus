using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Components.Dialogs;
using Servicentre.ReceptionsPlus.App.Database;

namespace Servicentre.ReceptionsPlus.App.Components;
public partial class ActionsHistorics {
    private List<InventoryMovementDetail> _inventoryMovementsDetails = new List<InventoryMovementDetail>();
    private string _searchString;
    private bool _isLoading;
    private bool _isClickPending = false;
    private bool FilterRefFunc(InventoryMovementDetail element) => FilterFunc(element, _searchString);
    private bool FilterFunc(InventoryMovementDetail element, string searchString) {
        if (string.IsNullOrWhiteSpace(searchString)) return true;
        if (element.ReferenceNo.Contains(searchString, StringComparison.OrdinalIgnoreCase)) return true;
        if (element.ProductNumber.Contains(searchString, StringComparison.OrdinalIgnoreCase)) return true;
        if (element.SupplierProductNumber.Contains(searchString, StringComparison.OrdinalIgnoreCase)) return true;
        if (element.ProductDescription.Contains(searchString, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] IDialogService DialogService { get; set; }
    [Inject] ILogger<ActionsHistorics> Logger { get; set; }
    [Inject] IServiceProvider ServiceProvider { get; set; }

    private async void RowClickEvent(TableRowClickEventArgs<InventoryMovementDetail> args) {
        if (_isClickPending) return;
        _isClickPending = true;
        await Task.Delay(300); // Adjust delay as needed.
        _isClickPending = false;
        DialogService.Show<ReprintDialog>(
            "Réimprimer étiquette",
            new DialogParameters {
                { nameof(ReprintDialog.InventoryMovementDetail), args.Item } 
            },
            new DialogOptions { 
                CloseOnEscapeKey = true, 
                NoHeader = true, 
                MaxWidth = MaxWidth.Small,
                BackdropClick = true,
            }
        );
    }

    protected override async Task OnInitializedAsync() {
        _isLoading = true;
        try {
            using var scope = ServiceProvider.CreateScope();
            var receptionContext = scope.ServiceProvider.GetRequiredService<ReceptionContext>();
            // TODO: perform smarter querying here.
            // See: https://learn.microsoft.com/en-us/ef/core/querying/pagination
            // For now, I'll just limit the resultset to a hardcoded amount to avoid
            // an enormous page load in the future.
            var movementDetails = await receptionContext.InventoryMovementDetails
                .Include(x => x.Action)
                .Include(x => x.ReferenceType)
                .Include(x => x.Movement)
                .ThenInclude(x => x.Session)
                .OrderByDescending(x => x.Movement.StartTime)
                .Take(5000)
                .ToListAsync();
            _inventoryMovementsDetails = movementDetails;
        }
        catch (Exception ex) {
            Snackbar.Add($"Erreur s'est produite lors de la récupération des données: {ex.Message}", Severity.Error);
            Logger.LogError(ex, "Error initializing page");
        }
        finally {
            _isLoading = false;
        }
    }
}
