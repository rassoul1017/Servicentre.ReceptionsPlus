using Microsoft.EntityFrameworkCore;
using Servicentre.Database;

namespace Servicentre.ReceptionsPlus.App.Services;
public class ReprintService {
    private readonly ILogger<ReprintService> _logger;
    private readonly ServicentreContext _servicentreContext;

    public ReprintService(
        ILogger<ReprintService> logger,
        ServicentreContext servicentreContext
        ) {
        _logger = logger;
        _servicentreContext = servicentreContext;
    }

    public record Header(string ProjectDesc, string ProjectManager, string ClientName);
    
    public async Task<Header> GetCallHeader(string callNo) {
        FormattableString query = $"""
        WITH CALLS AS (
            SELECT * FROM APPEL
            UNION ALL
            SELECT * FROM CAPPEL
        )
        SELECT 
            ProjectDesc = LOGS,
            ProjectManager = ASSIGNE,
            ClientName = CLIENT
        FROM CALLS
        WHERE JOB = {callNo}
        """;
        var result = await _servicentreContext.Database
            .SqlQuery<Header>(query)
            .ToListAsync();
        return result.FirstOrDefault();
    }

    public async Task<Header> GetAssemblyOrderHeader(string assemblyOrderNo) {
        FormattableString query = $"""
        SELECT 
            ProjectDesc = DP.DescProjet,
            ProjectManager = USR.NOM_DE_CODE,
            ClientName = DP.NomClient
        FROM AssemblageOrdreListe AOL
        LEFT JOIN GESTIONPROJET_PROJET_SOUSPROJETS_ETAPES_BUDGET_ACTIVITES SPEBA ON AOL.ID_BudgetActivite = SPEBA.ID_BudgetActivite
        JOIN GESTIONPROJET_PROJET_SOUSPROJETS_ETAPES SPE ON SPEBA.ID_Etape = SPE.ID_Etape
        JOIN GESTIONPROJET_PROJET_SOUSPROJETS SP ON SPE.ID_SousProjet = SP.ID_SousProjet
        JOIN GESTIONPROJET_DETAILPROJET DP ON SP.ID_Projet = DP.ID_Projet
        LEFT JOIN USAGER USR ON DP.ID_ChargeProjet = USR.NOTH
        WHERE NoOrdreAss_oa = {assemblyOrderNo}
        """;
        return await _servicentreContext.Database
            .SqlQuery<Header>(query)
            .SingleAsync();
    }

    public record ProductInfo(string PartNumber, string Description, string Location, string Unit, double Qty);
    public async Task<ProductInfo?> GetProductInfo(string PrNumber) {
        FormattableString query = $"""
        SELECT
            PartNumber = pr.PrNumber,
            Description = IsNull(pr.PrDescription1, ''),
            Location = IsNull(pr.PrLocation, ''),
            Unit = IsNull(pr.PrLongUnitCode, ''),
            Qty = pr.PrQtyOnHand
        FROM Produits_Acomba pr
        WHERE
            pr.PrNumber LIKE {PrNumber}
        """;
        return await _servicentreContext.Database
            .SqlQuery<ProductInfo>(query)
            .SingleOrDefaultAsync();
    }
}
