using Servicentre.ReceptionsPlus.App.Acomba;
using Servicentre.Database;
using Microsoft.EntityFrameworkCore;
using Dapper;
using InterpolatedSql.Dapper;

namespace Servicentre.ReceptionsPlus.App.Services;

public class ReceptionService {
    private readonly ILogger<ReceptionService> _logger;
    private readonly UserService _userService;
    private readonly AssemblyOrderService _assemblyOrderService;
    private readonly ReprintService _callService;
    private readonly WarehouseService _warehouseService;
    private readonly ServicentreContext _servicentreContext;
    private readonly AcombaService _acombaService;
    private readonly ServicentreSyncService _servicentreSyncService;

    public ReceptionService(
        ILogger<ReceptionService> logger,
        WarehouseService warehousesService,
        UserService usersService,
        AssemblyOrderService assemblyOrdersService,
        ReprintService callsService,
        ServicentreContext servicentreContext,
        AcombaService acombaService,
        ServicentreSyncService servicentreSyncService 
        )
    {
        _logger = logger;
        _userService = usersService;
        _warehouseService = warehousesService;
        _assemblyOrderService = assemblyOrdersService;
        _callService = callsService;
        _servicentreContext = servicentreContext;
        _acombaService = acombaService;
        _servicentreSyncService = servicentreSyncService;
    }

    public async Task<List<PurchaseOrder>> GetPurchaseOrders() => await GetPurchaseOrdersBase();
    public async Task<PurchaseOrder> GetPurchaseOrder(string poNo, int poReceivableOffset) {
        var orders = await GetPurchaseOrdersBase(new PurchaseOrderKey(poNo, poReceivableOffset));
        return orders.FirstOrDefault();
    }
    private async Task<List<PurchaseOrder>> GetPurchaseOrdersBase(PurchaseOrderKey? key = null) {
        FormattableString query = $"""
        SELECT
            Number = inv.InInvoiceNumber,
            InvoiceType = inv.InInvoiceType,
            ReceivableOffset = inv.InReceivableOffset,
            SupplierName = su.SuName,
            Name = inv.InName,
            Date = inv.InDate,
            ShipName = inv.InShipName,
            LineCount = lines.LineCount
        FROM dbo.Facturation_Acomba_Entetes inv
        LEFT JOIN dbo.Fournisseurs_Acomba su ON su.SuNumber = inv.InCustomerSupplierNumber
        CROSS APPLY (
            SELECT LineCount = Count(*)
            FROM dbo.FACTURATION_ACOMBA_LIGNES FAL
            WHERE 1=1
                AND FAL.InInvoiceNumber = inv.InInvoiceNumber
                AND FAL.InInvoiceType = inv.InInvoiceType
                AND FAL.InReceivableOffset = inv.InReceivableOffset
                AND (
                    FAL.ILOrderedQty - IsNull(FAL.ILInvoicedQty, 0)
                ) > 0
        ) lines
        WHERE 1=1
            AND inv.InInvoiceType = 5 
            AND inv.InReceivableOffset IN (0,1) 
            AND (
                IsNull({key?.Number}, '') = '' 
                OR (
                    inv.InInvoiceNumber = {key?.Number}
                    AND inv.InReceivableOffset = {key?.ReceivableOffset}
                )
            )
            AND lines.LineCount > 0
        ORDER BY
            Number;
        """;
        var conn = _servicentreContext.Database.GetDbConnection();
        var orders = await conn.QueryBuilder(query).QueryAsync<PurchaseOrder>();
        return orders.ToList();
    }

    public async Task<List<PurchaseOrderLine>> GetPurchaseOrderLines(string poNo, int poReceivableOffset) => await GetPurchaseOrderLineBase(poNo, poReceivableOffset);
    public async Task<PurchaseOrderLine> GetPurchaseOrderLine(string poNo, int poReceivableOffset, int lineNumber) {
        var lines = await GetPurchaseOrderLineBase(poNo, poReceivableOffset, lineNumber);
        return lines.FirstOrDefault();
    }
    private async Task<List<PurchaseOrderLine>> GetPurchaseOrderLineBase(string poNo, int poReceivableOffset, int? lineNumber = null) {
        FormattableString query = $"""
        SELECT
            PoNo = FAL.InInvoiceNumber,
            PoReceivableOffset = FAL.InReceivableOffset,
            LineNumber = FAL.ILLineNumber,
            PartNumber = FAL.ILProductNumber,
            SupplierPartNumber = IsNull(FAL.ILProductSupplierNumber, ''),
            Unit = IsNull(PA.PrLongUnitCode, ''),
            Description = IsNull(FAL.ILDescription, ''),
            DateReception = DFL.DATE_LIVRAISON,
            QtyPurchased = IsNull(FAL.ILOrderedQty, 0),
            QtyToMove = IsNull(FAL.ILOrderedQty - FAL.ILInvoicedQty, 0),
            QtyRcvd = IsNull(FAL.ILInvoicedQty, 0),
            WarehouseId = IsNull(Cast(ENT.ID as int), -1),
            Location = IsNull(WP.[Location], ''),
            ReferenceNo = Coalesce(
                NULLIF(CAST(AOD.NoOrdreAss_oad AS VARCHAR(50)), '0'),
                NULLIF(CAST(DFL.NO_APPEL AS VARCHAR(50)), '0'),
                ''
            ),
            ReferenceType = CASE
                WHEN IsNull(AOD.NoOrdreAss_oad, '') != '' THEN 1
                WHEN IsNull(DFL.NO_APPEL, '') != '' THEN 2
                ELSE 0
                END,
            ReferenceEntryId = Coalesce(
                AOD.NoSeq_oad,
                NullIf(Cast(DFL.NO_LIGNE_PRODUIT_APPEL as int), 0),
                0
            ),
            OaStatus = oa.Statut_oa
        FROM dbo.Facturation_Acomba_Lignes FAL
        LEFT JOIN dbo.DPlus_Facturation_Lignes DFL 
            ON DFL.NO_TRANSACTION  = FAL.InInvoiceNumber
            AND DFL.TYPE_TRANSACTION = FAL.InInvoiceType
            AND DFL.RECEVABLE = FAL.InReceivableOffset
            AND DFL.NO_LIGNE = FAL.ILLineNumber
        LEFT JOIN dbo.Appel APL ON DFL.NO_APPEL = APL.JOB
        LEFT JOIN dbo.CAppel CAPL ON DFL.NO_APPEL = CAPL.JOB
        LEFT JOIN dbo.AssemblageOrdreDetail AOD ON AOD.NoSeq_oad = DFL.NoSeq_oad
        LEFT JOIN dbo.AssemblageOrdreListe oa ON oa.NoOrdreAss_oa = AOD.NoOrdreAss_oad
        LEFT JOIN dbo.Entrepots ENT ON ENT.ID = DFL.ID_ENTREPOT
        LEFT JOIN dbo.Products PR ON FAL.ILProductNumber = PR.ProductNumber
        LEFT JOIN dbo.Produits_Acomba PA ON PR.ProductNumber = PA.PrNumber
        LEFT JOIN dbo.WarehouseProducts WP ON PR.Id = WP.ProductId AND WP.WarehouseId = ENT.ID
        WHERE 1=1
            AND FAL.InInvoiceType = 5
            AND FAL.InInvoiceNumber = {poNo}
            AND FAL.InReceivableOffset = {poReceivableOffset}
            AND (
                {lineNumber} IS NULL
                OR FAL.ILLineNumber = {lineNumber}
            )
            AND (
                FAL.ILOrderedQty - IsNull(FAL.ILInvoicedQty, 0)
            ) > 0
        """;
        var conn = _servicentreContext.Database.GetDbConnection();
        var lines = await conn.QueryBuilder(query).QueryAsync<PurchaseOrderLine>();
        return lines.ToList();
    }

    // --

    private async Task AddReception(AcombaInvoice invoice, AcombaInvoiceLine invoiceLine, ProductInfo product, string userName) {
        var id = await _servicentreContext.GetNextIdAsync("RECEPTIONS");
        var lineId = await _servicentreContext.GetNextIdAsync("RECEPTIONS_ITEMS");
        var reception = new Reception() { 
            Id = id,
            NoAchat = invoice.InInvoiceNumber,
            Recevable = invoice.InReceivableOffset,
            DateReception = DateTime.Today,
            NoFournisseur = invoice.InCustomerSupplierNumber,
            Reference = invoice.InReference,
            Usager = userName,
            DateHeure = DateTime.Now
        };
        var receptionLine = new ReceptionsItem() {
            IdReception = id,
            Id = lineId,
            NoLigne = 1, // Always one (for now).
            NoProduit = invoiceLine.ILProductNumber,
            Description = invoiceLine.ILDescription,
            ProductGroup = invoiceLine.ILProductGroupNumber,
            QteAchat = invoiceLine.ILOrderedQty,
            QteRecue = invoiceLine.ILInvoicedQty - product.QtyToMove,
            QteRecept = product.QtyToMove,
            PrixAchat = (decimal)invoiceLine.ILSellingPrice,
            PrixRecept = (decimal)invoiceLine.ILSellingPrice,
            PrixReceptDeviseInv = 0, // ?
            IdEntrepot = product.WarehouseId,
            NoProjetSysComptable = invoiceLine.ILProjectNumber,
            FacteurConversion = 1,
            NoLot = "",
            HasSerial = false,
            NomUniteAch = "",
            NomUniteInv = "",
            ProductGl = "",
            QteEtiquette = 0, // ?
            FraisTransport = 0,
            FraisDouane = 0,
            FraisSupp = 0,
        };
        if (product.KnownReferenceType == KnownReferenceType.Appel) {
            var parsed = double.TryParse(product.ReferenceNo, out var jobNo);
            if (!parsed) throw new Exception($"Can't parse referenceNo ({product.ReferenceNo}) as double.");
            receptionLine.RefJob = jobNo;
            receptionLine.RefNop = product.ReferenceEntryId;
        }
        if (product.KnownReferenceType == KnownReferenceType.OrdreAssemblage) {
            receptionLine.NoSeqOad = product.ReferenceEntryId;
        }
        _servicentreContext.Receptions.Add(reception);
        _servicentreContext.ReceptionsItems.Add(receptionLine);
        await _servicentreContext.SaveChangesAsync();
    }

    // --

    /// <summary>
    /// Receive parts acquired from a purchase in Servicentre & Acomba.
    /// </summary>
    /// <param name="poNo">PurchaseOrder number</param>
    /// <param name="poLine">PurchaseOrder line number</param>
    public async Task<OperationResult> ProcessReception(string username, PurchaseOrder po, PurchaseOrderLine poLine) {
        ArgumentNullException.ThrowIfNull(username, nameof(username));
        ArgumentNullException.ThrowIfNull(poLine, nameof(poLine));
        if (poLine.QtyToMove < 0) {
            return new OperationResult(success: false, $"Qté à réceptionnée est négative");
        }
        else if (poLine.QtyToMove == 0) {
            return new OperationResult(success: false, $"Qté à réceptionnée est nulle / zéro");
        }
        try {
            _logger.LogInformation(
                $"Reception"
                + $" | PO:{po.Number} | Line:{poLine.LineNumber} | Qty:{poLine.QtyToMove}"
                + $" | Part:{poLine.PartNumber} | Ref:{poLine.ReferenceNo} | User:{username}"
            );
            _servicentreContext.Database.BeginTransaction();
            var user = await _userService.GetUserByUsername(username);
            
            _logger.LogInformation("Reception > Acomba: creating purchase receipt...");
            var (acoResult, product, invoice, invoiceLine) = await _acombaService.ReceiveAsync(po, poLine);

            _logger.LogInformation("Reception > Servicentre: syncing entities with Acomba...");
            await _servicentreSyncService.SyncProduct(product);
            await _servicentreSyncService.SyncInvoiceLine(invoice, invoiceLine);

            _logger.LogInformation("Reception > Servicentre: adding warehouse product quantity...");
            await _warehouseService.AddStockFromPurchase(
                poLine.PartNumber,
                poLine.WarehouseId,
                poLine.QtyToMove
            );

            _logger.LogInformation("Reception > Servicentre: adding warehouse trace...");
            await _warehouseService.AddTrace(
                user,
                product,
                poLine.WarehouseId,
                WhsLogRefType.Reception,
                po.Number,
                poLine.QtyToMove,
                comment: $"Réception commande: {po.Number}"
            );

            _logger.LogInformation("Reception > Servicentre: adding reception...");
            await AddReception(invoice, invoiceLine, poLine, username);

            // ----------------------------------------
            // Pick in assembly order / call
            // ----------------------------------------
            var isOA = poLine.KnownReferenceType == KnownReferenceType.OrdreAssemblage;
            var isCall = poLine.KnownReferenceType == KnownReferenceType.Appel;
            if (isOA || isCall) {
                _logger.LogInformation($"Reception > Servicentre: picking in {(isOA ? "assembly order" : "call")}...");
                if (isOA) await _assemblyOrderService.Receive(user, poLine, product);
                if (isCall) await ReceiveInCall(poLine);
                var comment = isOA ?
                    $"OA-PROD {poLine.ReferenceNo}" :
                    $"APPEL - {poLine.ReferenceNo}";
                await _warehouseService.RemoveStock(poLine, poLine.QtyToMove);
                await _warehouseService.AddTrace(
                    user,
                    product,
                    poLine.WarehouseId,
                    isOA ?
                        WhsLogRefType.OrdreAssemblage :
                        WhsLogRefType.Appel,
                    poLine.ReferenceNo,
                    -poLine.QtyToMove,
                    comment
                );
                _logger.LogInformation("Reception > Acomba: remove from inventory...");
                (acoResult, product) = await _acombaService.AdjustProductQtyAsync(
                    poLine.PartNumber,
                    -poLine.QtyToMove,
                    comment
                );
                _logger.LogInformation("Reception > Servicentre: syncing product table...");
                await _servicentreSyncService.SyncProduct(product);
            };
            await _servicentreContext.SaveChangesAsync();
            await _servicentreContext.Database.CommitTransactionAsync();
            return new OperationResult(success: true, "Réception effectuée avec succès");
        }
        catch (Exception ex) {
            await _servicentreContext.Database.RollbackTransactionAsync();
            _logger.LogError(ex, "Reception: Error occured, rolling back transaction");
            return new OperationResult(success: false, ex.Message);
        }
    }

    // --

    private async Task ReceiveInCall(PurchaseOrderLine line) {
        var Qty = line.QtyToMove;
        var JOB = line.ReferenceNo;
        var NOP = line.ReferenceEntryId;
        FormattableString query = $"""
        UPDATE dbo.Appel_Piece SET 
            Qte_Recue += {Qty}, 
            Qty += {Qty} 
        WHERE Job = {JOB} 
            AND NoP = {NOP}
        
        UPDATE dbo.cAppel_Piece SET 
            Qte_Recue += {Qty}, 
            Qty += {Qty} 
        WHERE Job = {JOB} 
            AND NoP = {NOP} 
        """;
        await _servicentreContext.Database.ExecuteSqlAsync(query);
    }
}