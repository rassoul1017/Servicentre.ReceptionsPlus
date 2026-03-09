using Microsoft.EntityFrameworkCore;
using Servicentre.Database;

namespace Servicentre.ReceptionsPlus.App.Services; 
/// <summary>
/// Sync Servicentre's various Acomba tables (which are read-only copies used for reporting).
/// </summary>
public class ServicentreSyncService {
    private readonly ILogger<ServicentreSyncService> _logger;
    private readonly ServicentreContext _servicentreContext;

    public ServicentreSyncService(
        ILogger<ServicentreSyncService> logger,
        ServicentreContext servicentreContext
        ) {
        _logger = logger;
        _servicentreContext = servicentreContext;
    }

    /// <summary>
    /// Sync invoice line in Servicentre's Acomba invoice line table (invoicedQty only).
    /// </summary>
    /// <param name="invoice"></param>
    /// <param name="invoiceLine"></param>
    /// <returns></returns>
    public async Task SyncInvoiceLine(AcombaInvoice invoice, AcombaInvoiceLine invoiceLine) {
        await _servicentreContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE dbo.Facturation_Acomba_Lignes SET 
                ILInvoicedQty = {invoiceLine.ILInvoicedQty}
            WHERE 
                InInvoiceNumber = {invoice.InInvoiceNumber}
                AND ILLineNumber = {invoiceLine.ILLineNumber}
                AND InInvoiceType = {invoice.InInvoiceType}
                AND InReceivableOffset = {invoice.InReceivableOffset}
            """
        );
    }

    /// <summary>
    /// Sync product in Servicentre's Acomba product table (quantities only).
    /// </summary>
    /// <param name="pr"></param>
    /// <returns></returns>
    public async Task SyncProduct(AcombaProduct pr) {
        await _servicentreContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE Produits_Acomba SET 
                PrQtyOnHand = {pr.PrQtyOnHand},
                PrQtyPurchasing = {pr.PrQtyPurchasing}, 
                PrTotalOnHand = {pr.PrTotalOnHand}, 
                PrTotalPurchasing = {pr.PrTotalPurchasing}
            WHERE PrNumber = {pr.PrNumber}
            """
        );
    }
}
