using Servicentre.ReceptionsPlus.App.Acomba;
using Servicentre.Database;
using Microsoft.EntityFrameworkCore;
using InterpolatedSql.Dapper;
using Dapper;

namespace Servicentre.ReceptionsPlus.App.Services;

/// <summary>
/// Restock products from assembly orders to inventory.
/// </summary>
public class RestockService {
    private readonly UserService _userService;
    private readonly AssemblyOrderService _assemblyOrderService;
    private readonly ILogger<RestockService> _logger;
    private readonly ServicentreContext _servicentreContext;
    private readonly AcombaService _acombaService;
    private readonly ServicentreSyncService _servicentreSyncService;
    private readonly WarehouseService _warehouseService;

    public RestockService(
        ServicentreContext servicentreContext,
        ILogger<RestockService> logger,
        UserService usersService,
        WarehouseService warehousesService,
        AssemblyOrderService assemblyOrdersService,
        AcombaService acombaService,
        ServicentreSyncService servicentreSyncService
    ) {
        _userService = usersService;
        _warehouseService = warehousesService;
        _assemblyOrderService = assemblyOrdersService;
        _logger = logger;
        _servicentreContext = servicentreContext;
        _acombaService = acombaService;
        _servicentreSyncService = servicentreSyncService;
    }

    public async Task<List<RestockHeader>> GetAssemblyOrders(string? number = null) {
        FormattableString query = $"""
        SELECT 
            Number = oa.NoOrdreAss_oa,
            AssemblyOrderProductNo = oa.NoProduit_oa,
            Description = IsNull(ass.Description_prd, ''),
            QtyToProduce = oa.QuantiteAProduire_oa,
            QtyProduced = oa.QuantiteProduite_oa,
            StartDate = oa.DateDebut_oa,
            EndDate = oa.DateFin_oa,
            ShippingDate = oa.DateLiv_oa,
            Status = oa.Statut_oa,
            Priorite = IsNull(oa.Priorite_oa, 1),
            Strategie = IsNull(oa.Strategie_oa, 0),
            SumMinutesHumainesPrevu = det.SumMinutesHumainesPrevu,
            SumMinutesMachinesPrevu = det.SumMinutesMachinesPrevu,
            SumMinutesHumainesReel = det.SumMinutesHumainesReel,
            SumMinutesMachinesReel = det.SumMinutesMachinesReel,
            Entrepot = dep.NomDepartement
        INTO #Headers
        FROM dbo.AssemblageOrdreListe oa
        -- Assembly Orders aren't required to link to an existing assembly.
        LEFT JOIN dbo.AssemblageListe ass ON oa.NoProduit_oa = ass.NoProduit_prd
        JOIN dbo.AssemblageDepartements dep ON oa.ID_Departement_oa = dep.ID_Departement
        CROSS APPLY (
            SELECT
                QuantiteProd = Sum(IsNull(det.QuantiteProd_oad, 0)),
                SumMinutesHumainesPrevu = Sum(IsNull(det.HeuresHumaines_oad, 0)),
                SumMinutesMachinesPrevu = Sum(IsNull(det.HeuresMachines_oad, 0)),
                SumMinutesHumainesReel = Sum(IsNull(det.HeuresHumainesProd_oad, 0)),
                SumMinutesMachinesReel = Sum(IsNull(det.HeuresMachinesProd_oad, 0))
            FROM dbo.AssemblageOrdreDetail det
            WHERE det.NoOrdreAss_oad = oa.NoOrdreAss_oa
        ) det
        WHERE 
            oa.Statut_oa NOT IN (
                4  -- Terminé (Historique)
            )
            AND det.QuantiteProd > 0
            AND (
                IsNull({number}, '') = ''
                OR oa.NoOrdreAss_oa = {number}
            )
        ORDER BY 
            OA.NoOrdreAss_oa;
        ----------------
        -- Resultset A
        ----------------
        SELECT * 
        FROM #Headers
        ORDER BY
            Number;
        ----------------
        -- Resultset B
        ----------------
        SELECT 
            ReferenceType = 1,
            ReferenceNo = det.NoOrdreAss_oad,
            ReferenceEntryId = det.NoSeq_oad,
            PartNumber = det.NoElem_oad,
            HasMin = Cast(
                CASE WHEN whsPr.MinQty >= 1 THEN 1 ELSE 0 END
                as bit
            ),
            SupplierPartNumber = IsNull(supPr.PSCatalogNumber, ''),
            Description = IsNull(pr.ProductDescription, ''),
            Location = IsNull(whsPr.Location, ''),
            WarehouseId = whsPr.WarehouseID,
            Qty = IsNull(det.Quantite_oad, 0),
            QtyProd = IsNull(det.QuantiteProd_oad, 0),
            QtyRes = IsNull(det.QuantiteRes_oad, 0),
            QtyAchat = IsNull(det.QuantiteAchat_oad, 0),
            QtyRcvd = IsNull(det.QuantiteRecue_oad, 0),
            QtyToMove = Cast(1 as float),
            Unit = IsNull(prAco.PrLongUnitCode, '')
        FROM #Headers oa
        JOIN dbo.AssemblageOrdreDetail det ON det.NoOrdreAss_oad = oa.Number
        JOIN dbo.Products pr ON pr.ProductNumber = det.NoElem_oad
        JOIN dbo.WarehouseProducts whsPr 
            ON whsPr.ProductId = pr.Id 
            AND whsPr.WarehouseID = det.ID_Entrepot_oad
        JOIN dbo.Warehouses whs ON whs.Id = whsPr.WarehouseId
        LEFT JOIN dbo.Produits_Acomba prAco ON det.NoElem_oad = prAco.PrNumber
        LEFT JOIN dbo.Produits_Fourn_Link_Produits_Acomba supPrLink 
            ON supPrLink.PrProductNumber = prAco.PrNumber
            AND supPrLink.PrProductSupplierIndex = 1
        LEFT JOIN dbo.Produits_Fournisseurs_Acomba supPr 
            ON supPr.PSSupplierNumber = supPrLink.PSSupplierNumber
            AND supPr.PSCatalogNumber = supPrLink.PSCatalogNumber 
        WHERE IsNull(det.QuantiteProd_oad, 0) > 0
        ORDER BY
            det.NoSeqElem_oad;
        """;
        var conn = _servicentreContext.Database.GetDbConnection();
        var results = await conn.QueryBuilder(query).QueryMultipleAsync();
        var headers = results.Read<RestockHeader>().ToList();
        var lines = results.Read<RestockLine>().ToList();
        var headersByPK = headers.ToDictionary(x => x.Number);
        foreach (var line in lines) {
            var headerPK = line.ReferenceNo;
            if (headersByPK.TryGetValue(headerPK, out var header)) {
                header.Lines.Add(line);
            }
        }
        return headers;
    }

    public async Task<RestockLine> GetAssemblyOrderLine(int lineId) {
        FormattableString query = $"""
        SELECT 
            ReferenceType = 1,
            ReferenceNo = det.NoOrdreAss_oad,
            ReferenceEntryId = det.NoSeq_oad,
            PartNumber = det.NoElem_oad,
            HasMin = Cast(
                CASE WHEN whsPr.MinQty >= 1 THEN 1 ELSE 0 END
                as bit
            ),
            SupplierPartNumber = IsNull(supPr.PSCatalogNumber, ''),
            Description = IsNull(pr.ProductDescription, ''),
            Location = IsNull(whsPr.Location, ''),
            WarehouseId = whsPr.WarehouseID,
            Qty = IsNull(det.Quantite_oad, 0),
            QtyProd = IsNull(det.QuantiteProd_oad, 0),
            QtyRes = IsNull(det.QuantiteRes_oad, 0),
            QtyAchat = IsNull(det.QuantiteAchat_oad, 0),
            QtyRcvd = IsNull(det.QuantiteRecue_oad, 0),
            QtyToMove = Cast(1 as float),
            Unit = IsNull(prAco.PrLongUnitCode, '')
        FROM dbo.AssemblageOrdreDetail det 
        JOIN dbo.Products pr ON pr.ProductNumber = det.NoElem_oad
        JOIN dbo.WarehouseProducts whsPr 
            ON whsPr.ProductId = pr.Id 
            AND whsPr.WarehouseID = det.ID_Entrepot_oad
        JOIN dbo.Warehouses whs ON whs.Id = whsPr.WarehouseId
        LEFT JOIN dbo.Produits_Acomba prAco ON det.NoElem_oad = prAco.PrNumber
        LEFT JOIN dbo.Produits_Fourn_Link_Produits_Acomba supPrLink 
            ON supPrLink.PrProductNumber = prAco.PrNumber
            AND supPrLink.PrProductSupplierIndex = 1
        LEFT JOIN dbo.Produits_Fournisseurs_Acomba supPr 
            ON supPr.PSSupplierNumber = supPrLink.PSSupplierNumber
            AND supPr.PSCatalogNumber = supPrLink.PSCatalogNumber 
        WHERE 
            det.NoSeq_oad = {lineId}
        """;
        var conn = _servicentreContext.Database.GetDbConnection();
        return await conn.QueryBuilder(query).QuerySingleOrDefaultAsync<RestockLine>();
    }

    // --
    public async Task<OperationResult> ProcessRestock(string username, RestockHeader header, RestockLine line) {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(header.Number);
        var result = new OperationResult(success: false, "Aucune opération effectuée");
        if (line.QtyToMove < 0) {
            result.Message = "Une quantité négative n'est pas permis.";
        }
        else if (line.QtyToMove == 0) {
            result.Message = "La quantité est nulle (zéro), donc aucune opération effectuée.";
        }
        else if (line.QtyToMove > line.QtyProd) {
            var restockQty = line.QtyProd;
            var adjustmentQty = line.QtyToMove - line.QtyProd;
            result = await ProcessRestockBase(username, header, line with { QtyToMove = restockQty });
            if (!result.Success) return result;
            result = await ProcessAdjustment(username, line.WarehouseId, line.PartNumber, adjustmentQty);
            if (!result.Success) return result;
            result = new OperationResult(
                success: true,
                message: "La remise en inventaire a été divisée en deux opérations:"
                    + $" retrait de l'O.A. de {restockQty}"
                    + $" et ajustement d'inventaire de {adjustmentQty}"
            );
        }
        else {
            result = await ProcessRestockBase(username, header, line);
        }
        return result;
    }

    private async Task<OperationResult> ProcessRestockBase(string username, RestockHeader header, RestockLine line) {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(header.Number);
        if (line.QtyToMove < 0) {
            return new OperationResult(success: false, $"Qté à déplacer est négative");
        }
        else if (line.QtyToMove == 0) {
            return new OperationResult(success: false, $"Qté à déplacer est nulle / zéro");
        }
        try {
            _logger.LogInformation(
                $"Restock"
                + $" | OA:{header.Number} | Line:{line.ReferenceEntryId} | Qty:{line.QtyToMove}"
                + $" | Part:{line.PartNumber} | WhsID:{line.WarehouseId} | User:{username}"
            );
            await _servicentreContext.Database.BeginTransactionAsync();
            var user = await _userService.GetUserByUsername(username);
            var (acoResult, acoProduct) = await _acombaService.AdjustProductQtyAsync(
                line.PartNumber,
                line.QtyToMove,
                comment: line.ReferenceNo
            );
            await _servicentreSyncService.SyncProduct(acoProduct);
            await _assemblyOrderService.Restock(user, line, acoProduct);
            await _warehouseService.AddStock(line, line.QtyToMove);
            await _warehouseService.AddTrace(
                user,
                acoProduct,
                line.WarehouseId,
                WhsLogRefType.OrdreAssemblage,
                line.ReferenceNo,
                line.QtyToMove,
                $"RESTOCK {line.ReferenceNo}"
            );
            await _servicentreContext.SaveChangesAsync();
            await _servicentreContext.Database.CommitTransactionAsync();
            return new OperationResult(success: true, "Remise en inventaire effectuée avec succès");
        }
        catch (Exception ex) {
            await _servicentreContext.Database.RollbackTransactionAsync();
            _logger.LogError(ex, $"Transaction rolling back");
            return new OperationResult(success: false, ex.Message);
        }
    }

    private async Task<OperationResult> ProcessAdjustment(string username, int warehouseId, string partNumber, double qty) {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(partNumber);
        ArgumentNullException.ThrowIfNull(qty);
        var result = new OperationResult();
        try {
            _logger.LogInformation(
                $"Processing adjustement"
                + $" | Qty:{qty}"
                + $" | Part:{partNumber}" 
                + $" | WhsID:{warehouseId}"
                + $" | User:{username}"
            );
            await _servicentreContext.Database.BeginTransactionAsync();
            var user = await _userService.GetUserByUsername(username);
            var comment = "Ajustement inventaire";
            var (acoResult, acoProduct) = await _acombaService.AdjustProductQtyAsync(
                partNumber,
                qty,
                comment
            );
            await _servicentreSyncService.SyncProduct(acoProduct);
            await _warehouseService.AddStock(warehouseId, partNumber, qty);
            await _warehouseService.AddTrace(
                user,
                acoProduct,
                warehouseId,
                WhsLogRefType.Ajustement,
                referenceNo: string.Empty,
                qty: qty,
                comment: comment
            );
            await _servicentreContext.SaveChangesAsync();
            await _servicentreContext.Database.CommitTransactionAsync();
            result.Message = "Ajustement d'inventaire effectué avec succès";
            result.Success = true;
        }
        catch (Exception ex) {
            await _servicentreContext.Database.RollbackTransactionAsync();
            _logger.LogError(ex, $"Transaction rolling back");
            result.Success = false;
            result.Message = ex.Message;
        }
        return result;
    }
}