using InterpolatedSql.Dapper;
using Microsoft.EntityFrameworkCore;
using Servicentre.Database;
using Servicentre.ReceptionsPlus.App.Acomba;

namespace Servicentre.ReceptionsPlus.App.Services;

/// <summary>
/// Collect products in assembly orders
/// for which there are reserved quantites.
/// </summary>
public class CollectService {
    private int WAREHOUSE_DRUMMONDVILLE = 5;
    private readonly ServicentreContext _servicentreContext;
    private readonly UserService _usersService;
    private readonly AssemblyOrderService _assemblyOrdersService;
    private readonly ILogger<CollectService> _logger;
    private readonly AcombaService _acombaService;
    private readonly ServicentreSyncService _servicentreSyncService;
    private readonly WarehouseService _warehouseService;

    public CollectService(
        ServicentreContext servicentreContext,
        WarehouseService warehousesService,
        UserService usersService,
        AssemblyOrderService assemblyOrdersService,
        ILogger<CollectService> logger,
        AcombaService acombaService,
        ServicentreSyncService servicentreSyncService
    ) {
        _warehouseService = warehousesService;
        _usersService = usersService;
        _assemblyOrdersService = assemblyOrdersService;
        _servicentreContext = servicentreContext;
        _logger = logger;
        _acombaService = acombaService;
        _servicentreSyncService = servicentreSyncService;
    }

    public async Task<List<CollectHeader>> GetAssemblyOrders(string? number = null) {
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
                QuantiteRes = Sum(IsNull(det.QuantiteRes_oad, 0)),
                SumMinutesHumainesPrevu = Sum(IsNull(det.HeuresHumaines_oad, 0)),
                SumMinutesMachinesPrevu = Sum(IsNull(det.HeuresMachines_oad, 0)),
                SumMinutesHumainesReel = Sum(IsNull(det.HeuresHumainesProd_oad, 0)),
                SumMinutesMachinesReel = Sum(IsNull(det.HeuresMachinesProd_oad, 0))
            FROM dbo.AssemblageOrdreDetail det
            WHERE 1=1
                AND det.NoOrdreAss_oad = oa.NoOrdreAss_oa
                ----------------------------------------------
                -- Is filtering by warehouse really necessary?
                ----------------------------------------------
                AND (
                    CASE 
                    WHEN det.ID_Entrepot_oad = -1 THEN {WAREHOUSE_DRUMMONDVILLE}
                    ELSE det.ID_Entrepot_oad 
                    END 
                ) = {WAREHOUSE_DRUMMONDVILLE}
        ) det
        WHERE 
            oa.Statut_oa NOT IN (
                4  -- Terminé (Historique)
            )
            AND det.QuantiteRes > 0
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
            SupplierPartNumber = supPr.PSCatalogNumber,
            Description = pr.ProductDescription,
            Location = whsPr.Location,
            WarehouseId = whsPr.WarehouseID,
            Qty = det.Quantite_oad,
            QtyProd = IsNull(det.QuantiteProd_oad, 0),
            QtyRes = IsNull(det.QuantiteRes_oad, 0),
            QtyToMove = IsNull(det.QuantiteRes_oad, 0),
            QtyPurchased = IsNull(det.QuantiteAchat_oad, 0),
            QtyRcvd = IsNull(det.QuantiteRecue_oad, 0),
            Unit = prAco.PrLongUnitCode,
            DontPickup = IsNull(dp.C_5, 0)
        FROM #Headers oa
        JOIN dbo.AssemblageOrdreDetail det ON det.NoOrdreAss_oad = oa.Number
        JOIN dbo.Products pr ON pr.ProductNumber = det.NoElem_oad
        JOIN dbo.WarehouseProducts whsPr
            ON whsPr.ProductId = pr.Id
            AND whsPr.WarehouseID = det.ID_Entrepot_oad
        LEFT JOIN dbo.Produits_Acomba prAco ON prAco.PrNumber = det.NoElem_oad
        LEFT JOIN dbo.Produits_Fourn_Link_Produits_Acomba supPrLink 
            ON supPrLink.PrProductNumber = prAco.PrNumber
            AND supPrLink.PrProductSupplierIndex = 1
        LEFT JOIN dbo.Produits_Fournisseurs_Acomba supPr 
            ON supPr.PSSupplierNumber = supPrLink.PSSupplierNumber
            AND supPr.PSCatalogNumber = supPrLink.PSCatalogNumber 
        LEFT JOIN dbo.DPlus_Inventaire dp ON dp.ID = det.NoElem_oad
        WHERE 1=1
            AND (
                CASE 
                WHEN det.ID_Entrepot_oad = -1 THEN {WAREHOUSE_DRUMMONDVILLE}
                ELSE det.ID_Entrepot_oad 
                END
            ) = {WAREHOUSE_DRUMMONDVILLE}
            AND IsNull(det.QuantiteRes_oad, 0) > 0
        ORDER BY 
            det.NoSeqElem_oad -- Display order
        """;
        var conn = _servicentreContext.Database.GetDbConnection();
        var results = await conn.QueryBuilder(query).QueryMultipleAsync();
        var headers = results.Read<CollectHeader>().ToList();
        var lines = results.Read<CollectLine>().ToList();
        var headersByPK = headers.ToDictionary(x => x.Number);
        foreach (var line in lines) {
            var headerPK = line.ReferenceNo;
            if (headersByPK.TryGetValue(headerPK, out var header)) {
                header.Lines.Add(line);
            }
        }
        return headers;
    }

    public async Task<CollectLine> GetAssemblyOrderLine(int lineId) {
        FormattableString query = $"""
        SELECT
            ReferenceType = 1,
            ReferenceNo = det.NoOrdreAss_oad,
            ReferenceEntryId = det.NoSeq_oad,
            PartNumber = det.NoElem_oad,
            SupplierPartNumber = supPr.PSCatalogNumber,
            Description = pr.ProductDescription,
            Location = whsPr.Location,
            WarehouseId = whsPr.WarehouseID,
            Qty = det.Quantite_oad,
            QtyProd = IsNull(det.QuantiteProd_oad, 0),
            QtyRes = IsNull(det.QuantiteRes_oad, 0),
            QtyToMove = IsNull(det.QuantiteRes_oad, 0),
            QtyPurchased = IsNull(det.QuantiteAchat_oad, 0),
            QtyRcvd = IsNull(det.QuantiteRecue_oad, 0),
            Unit = prAco.PrLongUnitCode,
            DontPickup = IsNull(dp.C_5, 0)
        FROM dbo.AssemblageOrdreDetail det
        JOIN dbo.Products pr ON pr.ProductNumber = det.NoElem_oad
        JOIN dbo.WarehouseProducts whsPr
            ON whsPr.ProductId = pr.Id
            AND whsPr.WarehouseID = det.ID_Entrepot_oad
        LEFT JOIN dbo.Produits_Acomba prAco ON prAco.PrNumber = det.NoElem_oad
        LEFT JOIN dbo.Produits_Fourn_Link_Produits_Acomba supPrLink 
            ON supPrLink.PrProductNumber = prAco.PrNumber
            AND supPrLink.PrProductSupplierIndex = 1
        LEFT JOIN dbo.Produits_Fournisseurs_Acomba supPr 
            ON supPr.PSSupplierNumber = supPrLink.PSSupplierNumber
            AND supPr.PSCatalogNumber = supPrLink.PSCatalogNumber 
        LEFT JOIN dbo.DPlus_Inventaire dp ON dp.ID = det.NoElem_oad
        WHERE
            det.NoSeq_oad = {lineId}
        """;
        var conn = _servicentreContext.Database.GetDbConnection();
        return await conn.QueryBuilder(query).QuerySingleOrDefaultAsync<CollectLine>();
    }

    // --

    public async Task<OperationResult> ProcessCollect(string username, CollectHeader header, CollectLine line) {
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
        else if (line.QtyToMove > line.QtyRes) {
            return new OperationResult(success: false, $"Qté à déplacer supérieure à la disponibilité");
        }
        try {
            _logger.LogInformation(
                $"Collect"
                + $" | OA:{header.Number} | Line:{line.ReferenceEntryId} | Qty:{line.QtyToMove}"
                + $" | Part:{line.PartNumber} | WhsID:{line.WarehouseId} | User:{username}"
            );
            await _servicentreContext.Database.BeginTransactionAsync();
            var user = await _usersService.GetUserByUsername(username);
            var assemblyOrderNo = header.Number;
            var (acoResult, acoProduct) = await _acombaService.AdjustProductQtyAsync(
                line.PartNumber,
                -line.QtyToMove,
                comment: assemblyOrderNo
            );
            await _servicentreSyncService.SyncProduct(acoProduct);
            await _assemblyOrdersService.Collect(user, line, acoProduct);
            await _warehouseService.RemoveStock(line, line.QtyToMove);
            await _warehouseService.AddTrace(
                user,
                acoProduct,
                line.WarehouseId,
                WhsLogRefType.OrdreAssemblage,
                line.ReferenceNo,
                -line.QtyToMove,
                $"QA-PROD {assemblyOrderNo}"
            );
            await _servicentreContext.SaveChangesAsync();
            await _servicentreContext.Database.CommitTransactionAsync();
            return new OperationResult(success: true, "Cueillette effectuée avec succès");
        }
        catch (Exception ex) {
            await _servicentreContext.Database.RollbackTransactionAsync();
            _logger.LogError(ex, "Transaction rolling back");
            return new OperationResult(success: false, ex.Message);
        }
    }
}
