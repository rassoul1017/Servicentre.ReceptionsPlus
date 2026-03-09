using Microsoft.EntityFrameworkCore;
using Servicentre.Database;

namespace Servicentre.ReceptionsPlus.App.Services;

public class AssemblyOrderService {
    private readonly ILogger<AssemblyOrderService> _logger;
    private readonly ServicentreContext _servicentreContext; 

    public AssemblyOrderService(
        ILogger<AssemblyOrderService> logger,
        ServicentreContext servicentreContext
        ) {
        _logger = logger;
        _servicentreContext = servicentreContext;
    }

    /// <summary>
    /// Record an action taken on a line/entry.
    /// </summary>
    private async Task AddTrace(Usager user, IProductInfo product, AcombaProduct productAco, double qty) {
        var id = await _servicentreContext.GetNextIdAsync("AssemblageOrdreProduit");
        var trace = new Assemblageordreproduit { 
            NoOrdreAssQte = product.ReferenceNo,
            NodeIdOadQte = product.ReferenceEntryId,
            NoSeqQte = id,
            QuantiteQte = qty,
            NoElemQte = productAco.PrNumber,
            UniteQte = productAco.PrLongUnitCode,
            CoutantQte = productAco.PrLastCost,
            EntrepotQte = product.WarehouseId,
            NoAuteurQte = user.NomDeCode,
            DateCreeQte = DateTime.Now,
        };
        _servicentreContext.Assemblageordreproduits.Add(trace);
        await _servicentreContext.SaveChangesAsync();
    }

    public async Task Restock(Usager user, IProductInfo product, AcombaProduct productAco) {
        await _servicentreContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE AssemblageOrdreDetail SET
                Quantite_oad = CASE 
                    WHEN Quantite_oad < {product.QtyToMove} THEN 0
                    ELSE Quantite_oad - {product.QtyToMove}
                    END,
                QuantiteProd_oad = CASE 
                    WHEN QuantiteProd_oad < {product.QtyToMove} THEN 0
                    ELSE QuantiteProd_oad - {product.QtyToMove}
                    END
            WHERE NoSeq_oad = {product.ReferenceEntryId}
            """
        );
        await AddTrace(user, product, productAco, -product.QtyToMove);
    }

    public async Task Collect(Usager user, IProductInfo product, AcombaProduct productAco) {
        await _servicentreContext.Database.ExecuteSqlAsync(
            $"""
            UPDATE AssemblageOrdreDetail SET
                QuantiteProd_oad += {product.QtyToMove},
                QuantiteRes_oad -= {product.QtyToMove}
            WHERE NoSeq_oad = {product.ReferenceEntryId}
            """
        );
        await AddTrace(user, product, productAco, product.QtyToMove);
    }

    public async Task Receive(Usager user, ProductInfo product, AcombaProduct productAco) {
        await _servicentreContext.Database.ExecuteSqlAsync(
            $"""
            UPDATE AssemblageOrdreDetail SET
                QuantiteRecue_oad += {product.QtyToMove},
                QuantiteProd_oad += {product.QtyToMove}
            WHERE NoSeq_oad = {product.ReferenceEntryId}
            """
        );
        await AddTrace(user, product, productAco, product.QtyToMove);
    }
}