using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Servicentre.Database;
using Servicentre.ReceptionsPlus.App.Database;
using Servicentre.ReceptionsPlus.App.Models;

namespace Servicentre.ReceptionsPlus.App.Services;

/// <summary>
/// Helper used to keep track of user sessions and inventory movements across the application.
/// Starts a user session on login, starts an inventory movement when punched in, and handles inventory movements during shifts.
/// </summary>
public class SessionTracker {
    protected readonly ILogger<SessionTracker> _logger;
    private readonly CascadingValueSource<TrackingInfo> _trackingInfoSource;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes the tracker, with no session active until a user logs in.
    /// </summary>
    public SessionTracker(
        ILogger<SessionTracker> logger,
        CascadingValueSource<TrackingInfo> trackingInfoSource,
        IServiceProvider serviceProvider
        ) {
        _logger = logger;
        _trackingInfoSource = trackingInfoSource;
        _serviceProvider = serviceProvider;
    }

    private (
        ReceptionContext,
        ServicentreContext,
        UserService
    ) GetScopedServices() {
        var scope = _serviceProvider.CreateScope();
        return (
            scope.ServiceProvider.GetRequiredService<ReceptionContext>(),
            scope.ServiceProvider.GetRequiredService<ServicentreContext>(),
            scope.ServiceProvider.GetRequiredService<UserService>()
        );
    }

    // Unused after all.
    // We should remove this method, but first in the database we need
    // to remove the FK constraint to UserSession in InventoryMovement.
    private async Task<int> StartSessionAsync(Usager user) {
        _logger.LogInformation($"Starting user session for UserId {user.Noth}.");
        var session = new UserSession {
            UserId = (int)user.Noth,
            Username = user.NomDeCode,
            Date = DateTime.Now,
            StartTime = DateTime.Now,
            InventoryMovements = new List<InventoryMovement>()
        };
        var (_receptionContext, _, _) = GetScopedServices();
        _receptionContext.UserSessions.Add(session);
        await _receptionContext.SaveChangesAsync();
        return session.Id;
    }

    /// <summary>
    /// Starts a new inventory movement when the user punches in.
    /// </summary>
    public async Task StartMovementAsync(string username) {
        _logger.LogInformation($"Starting inventory movement for user {username}.");
        var (_receptionContext, _, _userService) = GetScopedServices();
        var user = await _userService.GetUserByUsername(username);
        var sessionId = await StartSessionAsync(user);
        var session = await _receptionContext.UserSessions.FirstAsync(x => x.Id == sessionId);
        var movement = new InventoryMovement {
            StartTime = DateTime.Now
        };
        session.InventoryMovements.Add(movement);
        await _receptionContext.SaveChangesAsync();
        await _trackingInfoSource.NotifyChangedAsync(new TrackingInfo() {
            MovementId = movement.Id,
            Username = username
        });
    }

    public async Task AddTrace(
        TrackingInfo trackingInfo,
        RestockLine line,
        KnownActionType actionType,
        Database.KnownReferenceType refType
    ) {
        var (_receptionContext, _servicentreContext, _) = GetScopedServices();
        var whs = await _servicentreContext.Warehouses.FirstAsync(x => x.Id == line.WarehouseId);
        var detail = new InventoryMovementDetail {
            ActionId = (int)actionType,
            ReferenceNo = line.ReferenceNo,
            ReferenceTypeId = (int)refType,
            ProductNumber = line.PartNumber,
            SupplierProductNumber = line.SupplierPartNumber,
            ProductDescription = line.Description,
            Qty = (decimal)line.QtyToMove,
            OriginId = line.ReferenceEntryId,
            Origin = line.ReferenceNo,
            DestinationId = line.WarehouseId,
            Destination = whs.Code,
        };
        var movement = await _receptionContext.InventoryMovements.FirstAsync(x => x.Id == trackingInfo.MovementId);
        movement.InventoryMovementDetails.Add(detail);
        await _receptionContext.SaveChangesAsync();
        string[] traces = [
            ..trackingInfo.Traces,
            $"RI:{line.ReferenceNo} {line.QtyToMove}x{line.PartNumber}"
        ];
        await _trackingInfoSource.NotifyChangedAsync(new TrackingInfo() {
            MovementId = trackingInfo.MovementId,
            Username = trackingInfo.Username,
            Traces = traces.AsReadOnly()
        });
    }

    public async Task AddTrace(
        TrackingInfo trackingInfo,
        CollectLine line, 
        KnownActionType actionType,
        Database.KnownReferenceType refType
    ) {
        var (_receptionContext, _servicentreContext, _) = GetScopedServices();
        var whs = await _servicentreContext.Warehouses.FirstAsync(x => x.Id == line.WarehouseId);
        var detail = new InventoryMovementDetail {
            ActionId = (int)actionType,
            ReferenceNo = line.ReferenceNo,
            ReferenceTypeId = (int)refType,
            ProductNumber = line.PartNumber,
            SupplierProductNumber = line.SupplierPartNumber,
            ProductDescription = line.Description,
            Qty = (decimal)line.QtyToMove,
            OriginId = line.WarehouseId,
            Origin = whs.Code,
            DestinationId = line.ReferenceEntryId,
            Destination = line.ReferenceNo,
        };
        var movement = await _receptionContext.InventoryMovements.FirstAsync(x => x.Id == trackingInfo.MovementId);
        movement.InventoryMovementDetails.Add(detail);
        await _receptionContext.SaveChangesAsync();
        string[] traces = [
            ..trackingInfo.Traces,
            $"CU:{line.ReferenceNo} {line.QtyToMove}x{line.PartNumber}"
        ];
        await _trackingInfoSource.NotifyChangedAsync(new TrackingInfo() {
            MovementId = trackingInfo.MovementId,
            Username = trackingInfo.Username,
            Traces = traces.AsReadOnly()
        });
    }

    public async Task AddTrace(TrackingInfo trackingInfo, PurchaseOrderLine line) {
        var (_receptionContext, _servicentreContext, _) = GetScopedServices();
        var whs = await _servicentreContext.Warehouses.FirstOrDefaultAsync(x => x.Id == line.WarehouseId);
        var detail = new InventoryMovementDetail {
            ActionId =
                line.KnownReferenceType == KnownReferenceType.OrdreAssemblage ? (int)KnownActionType.ReceptionOA :
                line.KnownReferenceType == KnownReferenceType.Appel ? (int)KnownActionType.ReceptionAppel :
                (int)KnownActionType.ReceptionInterne,
            // TODO: the reference here is either OA or Appel, but the referenceTypeId is PO?
            // That's wrong!
            ReferenceNo = line.ReferenceNo,
            ReferenceTypeId = (int)Database.KnownReferenceType.PO,
            ProductNumber = line.PartNumber,
            SupplierProductNumber = line.SupplierPartNumber,
            ProductDescription = line.Description,
            Qty = (decimal)line.QtyToMove,
            OriginId = 0,
            Origin = line.PoNo,
            DestinationId = !line.ReferenceNo.IsNullOrEmpty() ? line.ReferenceEntryId : line.WarehouseId,
            Destination = !line.ReferenceNo.IsNullOrEmpty() ? line.ReferenceNo : whs.Code,
        };
        var movement = await _receptionContext.InventoryMovements.FirstAsync(x => x.Id == trackingInfo.MovementId);
        movement.InventoryMovementDetails.Add(detail);
        await _receptionContext.SaveChangesAsync();
        string[] traces = [
            ..trackingInfo.Traces,
            $"RC:{line.PoNo} {line.QtyToMove}x{line.PartNumber}"
        ];
        await _trackingInfoSource.NotifyChangedAsync(new TrackingInfo() {
            MovementId = trackingInfo.MovementId,
            Username = trackingInfo.Username,
            Traces = traces.AsReadOnly()
        });
    }

    /// <summary>
    /// Completes the current inventory movement when the user punches out.
    /// </summary>
    /// <param name="actualTime">The actual time spent on the inventory movement.</param>
    public async Task EndMovementAsync(TrackingInfo trackingInfo, TimeSpan actualTime) {
        _logger.LogInformation($"Ending inventory movement with id {trackingInfo.MovementId}.");
        var (_receptionContext, _, _) = GetScopedServices();
        var movement = await _receptionContext.InventoryMovements.FirstAsync(x => x.Id == trackingInfo.MovementId);
        movement.EndTime = DateTime.Now;
        movement.Time = TimeOnly.FromTimeSpan(actualTime);
        await _receptionContext.SaveChangesAsync();
        await _trackingInfoSource.NotifyChangedAsync(new TrackingInfo() {
            Username = trackingInfo.Username
        });
    }
}
