using System.Data;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Servicentre.Database;
using Servicentre.ReceptionsPlus.App.Database;
using Servicentre.ReceptionsPlus.App.Options;
using InterpolatedSql.Dapper;
using Servicentre.ReceptionsPlus.App.Utilities;

namespace Servicentre.ReceptionsPlus.App.Services;

public class TimesheetService {
    private readonly ILogger<TimesheetService> _logger;
    private readonly ServicentreContext _servicentreContext;
    private readonly ReceptionContext _receptionContext;
    private readonly TimeSheetOptions _opts;
    private double _minimumWorkHoursPerEntry => _opts.MinimumWorkHoursPerEntry;
    private int _hourDecimals => _opts.HourDecimals;

    public TimesheetService(
        ILogger<TimesheetService> logger,
        ServicentreContext servicentreContext,
        ReceptionContext receptionContext,
        IOptions<TimeSheetOptions> timeSheetOptions
        ) {
        _logger = logger;
        _servicentreContext = servicentreContext;
        _receptionContext = receptionContext;
        _opts = timeSheetOptions.Value;
    }
    
    /// <summary>
    /// Convert an amount of minutes in hours.
    /// Eg. 30m=0.5h, 60m=1.0h, 90m=1.5h, 105m=1.75h
    /// </summary>
    /// <param name="minutes">Total minutes</param>
    /// <returns></returns>
    private double ConvertMinutesToHours(double minutes) {
        return Math.Round(
            ((int)minutes / 60) + (minutes % 60 / 60f),
            _hourDecimals
        );
    }

    public async Task<AddTimesheetResult> AddEntries(int movementId) {
        var result = AddTimesheetResult.OK;
        var movement = await _receptionContext
            .InventoryMovements
            .Include(x => x.Session)
            .Include(x => x.InventoryMovementDetails)
            .FirstOrDefaultAsync(x => x.Id == movementId);
        if (movement is null) throw new Exception($"Movement not found using ID:{movementId}");
        if (movement.InventoryMovementDetails.Count == 0) {
            _logger.LogWarning($"Movement (ID:{movementId}) contains no entry");
            return AddTimesheetResult.NO_ENTRY;
        }
        var totalTime = movement.Time.Value.ToTimeSpan();
        var skuCount = movement.InventoryMovementDetails.Count();
        if (skuCount == 0) {
            _logger.LogWarning("Sum of parts received is zero.");
        }
        var timePerSKU = skuCount == 0 ? totalTime : totalTime / (double)skuCount;
        var entries = movement.InventoryMovementDetails.Select(x => new TimesheetEntry() {
            Type = x.KnownActionId switch {
                KnownActionType.ReceptionInterne or
                KnownActionType.ReceptionOA or
                KnownActionType.RestockOA or
                KnownActionType.CollectOA => TimesheetEntryType.OA,
                KnownActionType.ReceptionAppel or
                KnownActionType.RestockAppel or
                KnownActionType.CollectAppel => TimesheetEntryType.Appel,
                _ => throw new NotImplementedException("Unknown entry time")
            },
            // RefNumber: for which OA or Appel the time is recorded.
            RefNumber = x.KnownActionId switch {
                KnownActionType.CollectOA or 
                KnownActionType.CollectAppel => x.Destination,
                
                KnownActionType.ReceptionInterne => "",

                KnownActionType.ReceptionOA or
                KnownActionType.ReceptionAppel => x.Destination,
                
                KnownActionType.RestockOA or
                KnownActionType.RestockAppel => x.Origin,

                _ => throw new NotImplementedException("Unknown entry time")
            },
            ProductNo = x.ProductNumber,
            Comment = x.KnownActionId switch {
                KnownActionType.ReceptionInterne or
                KnownActionType.ReceptionOA or
                KnownActionType.ReceptionAppel => "Réceptions de produit (A)",
                KnownActionType.RestockOA or
                KnownActionType.RestockAppel => "Remise en inventaire (A)",
                KnownActionType.CollectOA or
                KnownActionType.CollectAppel => "Cueillette de produit (A)",
                _ => "Action inconnue"
            },
            Username = movement.Session.Username,
            Time = timePerSKU.TotalMinutes
        }).ToList();
        await AddEntriesInAssemblyOrders(
            entries.Where(x => x.Type == TimesheetEntryType.OA).ToList()
        );
        await AddEntriesInCalls(
            entries.Where(x => x.Type == TimesheetEntryType.Appel).ToList()
        );
        return result;
    }

    private async Task AddEntriesInAssemblyOrders(List<TimesheetEntry> entries) {
        var OaActivityNo = _opts.AssemblyOrderActivity;
        var DefaultProjectNo = _opts.InternalProject;
        var DefaultSubProjectNo = _opts.InternalSubproject;
        var DefaultStepNo = _opts.InternalStep;
        var DefaultActivityNo = _opts.InternalActivity;
        foreach (var entry in entries) {
            var PrNumber = entry.ProductNo;
            var OaReference = entry.RefNumber;
            var query = """
            WITH
            OaProject AS (
                SELECT DISTINCT
                    DP.ID_Projet,
                    SUBPROJ.ID_SousProjet,
                    STEP.ID_Etape,
                    ACT.ID_BudgetActivite
                FROM AssemblageOrdreListe AOL
                    JOIN ASSEMBLAGEORDREDETAIL AOD ON AOL.NoOrdreAss_oa = AOD.NoOrdreAss_oad
                    JOIN Produits_Acomba P ON AOD.NoElem_oad = P.PrNumber
                    JOIN GestionProjet_Projet_SousProjets_Etapes_Budget_Activites ACT ON ACT.ID_BudgetActivite = AOL.ID_BudgetActivite
                    JOIN GestionProjet_Projet_SousProjets_Etapes STEP ON ACT.ID_Etape = STEP.ID_Etape
                    JOIN GestionProjet_Projet_SousProjets SUBPROJ ON STEP.ID_SousProjet = SUBPROJ.ID_SousProjet
                    JOIN GESTIONPROJET_DETAILPROJET DP ON SUBPROJ.ID_Projet = DP.ID_Projet
                WHERE   
                    P.PrNumber = @PrNumber
                    AND AOL.NoOrdreAss_oa = @OaReference
            ),
            DefaultProject AS (
                SELECT
                    SPEBA.ID_BudgetActivite
                FROM GESTIONPROJET_DETAILPROJET DP
                    LEFT JOIN GESTIONPROJET_PROJET_SOUSPROJETS SP ON SP.ID_Projet = DP.ID_Projet
                    LEFT JOIN GESTIONPROJET_PROJET_SOUSPROJETS_ETAPES SPE ON SP.ID_SousProjet = SPE.ID_SousProjet
                    LEFT JOIN GESTIONPROJET_PROJET_SOUSPROJETS_ETAPES_BUDGET_ACTIVITES SPEBA ON SPE.ID_Etape = SPEBA.ID_Etape
                WHERE
                    DP.NoProjet LIKE @DefaultProjectNo
                    AND SP.NoSousProjet LIKE @DefaultSubProjectNo
                    AND SPE.NoEtape LIKE @DefaultStepNo
                    AND SPEBA.NoActivite LIKE @DefaultActivityNo
            ),
            OaActivity AS (
                SELECT
                    act.ID_BudgetActivite
                FROM GESTIONPROJET_DETAILPROJET proj
                    JOIN GestionProjet_Projet_SousProjets subPrj ON subPrj.ID_Projet = proj.ID_Projet
                    JOIN GestionProjet_Projet_SousProjets_Etapes step ON step.ID_SousProjet = subPrj.ID_SousProjet
                    JOIN GestionProjet_Projet_SousProjets_Etapes_Budget_Activites act ON act.ID_Etape = step.ID_Etape
                WHERE 
                    proj.ID_Projet IN (SELECT ID_Projet FROM OaProject) 
                    AND subPrj.ID_SousProjet IN (SELECT ID_SousProjet FROM OaProject) 
                    AND step.ID_Etape IN (SELECT ID_Etape FROM OaProject) 
                    AND act.NoActivite LIKE @OaActivityNo
            )
            SELECT
                ActivityId = COALESCE(
                        (SELECT TOP 1 ID_BudgetActivite FROM OaActivity), 
                        (SELECT TOP 1 ID_BudgetActivite FROM DefaultProject)
                    );
            """;
            var conn = _servicentreContext.Database.GetDbConnection();
            var trx = _servicentreContext.Database.CurrentTransaction?.GetDbTransaction();
            var activityId = await conn.QuerySingleOrDefaultAsync<int>(
                sql: query, 
                param: new {
                    PrNumber,
                    OaReference,
                    OaActivityNo,
                    DefaultProjectNo,
                    DefaultSubProjectNo,
                    DefaultStepNo,
                    DefaultActivityNo,
                }, 
                transaction: trx
            );
            entry.ActivityId = activityId;
        }
        var entryGroupings = entries.GroupBy(x => x.ActivityId);
        foreach (var group in entryGroupings) {
            var activityId = group.First().ActivityId;
            var username = group.First().Username;
            var timeInMinutes = group.Sum(x => x.Time);
            var comment = string.Join(Environment.NewLine, group.Select(x => x.Comment).Distinct());
            // Note: column "comment" is varchar(250) & uses CRLF for newlines.
            // There's more than one row only if the comment string is longer than 250 characters.
            comment = comment.Truncate(250, truncateIndicator: "…");
            await AddEntryInAssemblyOrder(username, activityId, timeInMinutes, comment);
        }
    }

    private async Task AddEntryInAssemblyOrder(string username, int activityId, double timeInMinutes, string comment) {
        var workHours = ConvertMinutesToHours(timeInMinutes);
        workHours = workHours == 0 ? _minimumWorkHoursPerEntry : workHours;
        var entryId = await _servicentreContext.GetNextIdAsync("GestionProjet_SaisiesFeuilleDeTemps", NextIdStrategy.IncrementThenFetch);
        await _servicentreContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            DECLARE @UserId AS INT;
            DECLARE @UserHourlyCost AS DECIMAL(10,3);
            SELECT 
                @UserId = NOTH,
                @UserHourlyCost = SALAIRE_HORAIRE
            FROM USAGER
            WHERE NOM_DE_CODE LIKE {username};

            DECLARE @ActivityHourlyPrice AS DECIMAL(10,3);
            SELECT @ActivityHourlyPrice = Vendant
            FROM GestionProjet_Projet_SousProjets_Etapes_Budget_Activites
            WHERE ID_BudgetActivite = {activityId};

            INSERT INTO GestionProjet_SaisiesFeuilleDeTemps (
                ID_FeuilleDeTemps,
                TypeSaisieDeTemps,
                ID_Employe,
                ID_BudgetActivite,
                DateSaisie,
                Heures,
                CoutantTempsSimple,
                CoutantTempsEtDemi,
                CoutantTempsDouble,
                VendantTempsNonFacturable,
                VendantTempsSimple,
                VendantTempsEtDemi,
                VendantTempsDouble,
                Vendant,
                Coutant,
                Complete,
                Approuve,
                ApprobationFinale,
                ID_UserServicentre,
                DateCreation
            )
            VALUES (
                    {entryId},
                    0, -- Type: feuille de temps
                    @UserId,
                    {activityId},
                    Cast(GetDate() as date),
                    {workHours},
                    1, -- 1
                    0, -- 0
                    0, -- 0
                    0, -- 0
                    1, -- 1
                    0, -- 0
                    0, -- 0
                    @ActivityHourlyPrice,
                    @UserHourlyCost,
                    1, -- 1
                    0, -- 0
                    0, -- 0
                    @UserId,
                    GetDate()
            );

            INSERT INTO GestionProjet_SaisiesFeuilleDeTemps_Commentaires (
                ID_FeuilleDeTemps, 
                ID_Ligne, 
                Ligne
            )
            VALUES ( 
                {entryId}, 
                0, 
                {comment} 
            );
            """
        );
    }

    private async Task AddEntriesInCalls(List<TimesheetEntry> entries) {
        foreach (var group in entries.GroupBy(x => x.RefNumber)) {
            var callNo = double.Parse(group.Key);
            var username = group.First().Username;
            var timeInMinutes = group.Sum(x => x.Time);
            var comment = string.Join(Environment.NewLine, group.Select(x => x.Comment).Distinct());
            await AddEntryInCall(username, callNo, timeInMinutes, comment);
        }
    }

    private async Task AddEntryInCall(string username, double callNo, double timeInMinutes, string commentStr) {
        Appel? appel;
        AppelTemp temps;
        AppelTempsCommentaire comment;

        appel = await _servicentreContext.Appels.SingleOrDefaultAsync(x => x.Job == callNo);
        if (appel is not null) {
            temps = new AppelTemp();
            comment = new AppelTempsCommentaire();
            _servicentreContext.AppelTemps.Add(temps);
            _servicentreContext.AppelTempsCommentaires.Add(comment);
            temps.Noth = await _servicentreContext.AppelTemps.MaxAsync(x => x.Noth) + 1;
        }
        else { 
            appel = await _servicentreContext.Cappels.SingleOrDefaultAsync(x => x.Job == callNo);
            if (appel is null) {
                throw new Exception($"Appel not found using JOB={callNo}");
            }
            temps = new CappelTemp();
            comment = new CappelTempsCommentaire();
            _servicentreContext.CappelTemps.Add(temps as CappelTemp);
            _servicentreContext.CappelTempsCommentaires.Add(comment as CappelTempsCommentaire);
            temps.Noth = await _servicentreContext.CappelTemps.MaxAsync(x => x.Noth) + 1;
        }

        var user = await _servicentreContext.Usagers.FirstAsync(x => x.NomDeCode == username);
        var userHourlyRate = user.SalaireHoraire;
        var userId = user.Noth;

        // Category of rates
        var catType = _opts.CategoryForAppelTemps;
        
        // TODO:
        // Override category & comment for VENTE_PIECE.
        // It's an ugly hack, we should probably have a better way to handle this.
        var categoryVentePiece = "4_VENTE_PIECE";
        if (appel.Nom == categoryVentePiece) {
            catType = categoryVentePiece;
            commentStr = "Vente de piece (A)";
        }
        
        var catRate = await _servicentreContext.CategorieAppels.SingleAsync(x => x.Type == catType);
        var preferredRateClient = await _servicentreContext.SpeciauxClients.SingleOrDefaultAsync(x => x.Noclient == appel.FactureA);
        SpeciauxClientsItem? preferredRate = null;
        if (preferredRateClient is not null) {
            preferredRate = await _servicentreContext
                .SpeciauxClientsItems
                .SingleOrDefaultAsync(x => 
                    x.Noclient == preferredRateClient.Noclient
                    && x.CategorieAppel == catType
                );
        }
        var billWorkRate = preferredRate?.Tauxhoraire ?? catRate.Tauxhoraire;
        var billTravelRate = preferredRate?.Deplacement ?? catRate.Deplacement;
        var billKmRate = preferredRate?.Tauxkm ?? catRate.Tauxkm;

        var now = DateTime.Now;
        var workMinutes = timeInMinutes;
        var workHours = ConvertMinutesToHours(workMinutes);
        workHours = workHours == 0 ? _minimumWorkHoursPerEntry : workHours;
        var startHour = ConvertMinutesToHours(now.TimeOfDay.TotalMinutes);
        var endHour = startHour + workHours;

        temps.Job = appel.Job;
        temps.DateTemps = now;
        temps.Technicien = username;
        temps.Allocation = startHour;
        temps.Debut = startHour;
        temps.DepartReel = startHour;
        temps.DebutReel = startHour;
        temps.Fin = endHour;
        temps.Retour = endHour;
        temps.FinReel = endHour;
        temps.RetourReel = endHour;
        temps.Km = 0;
        temps.KmReel = 0;
        temps.Cout = userHourlyRate;
        temps.ChargeSociale = 0;
        temps.Categorie = catRate.Type;
        temps.TauxHoraireDeplacement = billTravelRate;
        temps.TauxHoraireTravail = billWorkRate;
        temps.CoutKm = catRate.CoutantBudgetaireKm;
        temps.TauxKm = billKmRate;
        temps.IdActivite = 0;
        temps.TauxFixeDeplacement = catRate.TauxFixeDeplacement;
        temps.TauxFixeTravail = false;
        temps.TauxFixeCp = catRate.TauxFixeCodePostal;
        temps.TarifMinimum = catRate.TarificationMinimum;
        temps.MontantFixeCp = catRate.TarifParDefautCp;
        temps.TauxFixeTravailLigne = catRate.TauxFixeTravailLigne;
        temps.TauxFixeDeplLigne = catRate.TauxFixeDeplLigne;
        temps.TauxFixeKmLigne = catRate.TauxFixeKmLigne;
        temps.TotalTravail = billWorkRate * (decimal)workHours;
        temps.TotalDeplacement = 0;
        temps.TotalDistance = 0;
        temps.GroupeTravail = (int)catRate.Groupe;
        temps.GroupeDepl = (int)catRate.GroupeDepl ;
        temps.ChampSuppData = "";
        temps.IdSalaire = 0;
        temps.CoutRegulier = userHourlyRate;
        temps.NoFacture = string.Empty;
        temps.IdTravailItem = -1;
        temps.IdEtape = -1;

        comment.Job = temps.Job;
        comment.Noth = temps.Noth;
        comment.Id = 0; // Line number
        comment.Ligne = commentStr; // Max: 90 characters

        await _servicentreContext.SaveChangesAsync();
    }
}

public enum AddTimesheetResult { 
    OK = 1,
    NO_ENTRY = 2
}