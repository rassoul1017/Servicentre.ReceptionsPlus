USE Newco;
DECLARE @OaNo nvarchar(100) = 'DEV';
DECLARE @PrNumber nvarchar(100) = 'GL-MT2500';
----------------------
-- Ordre assemblage
----------------------
SELECT 
    PartNo = oaLine.NoElem_oad,
    Qty = oaLine.Quantite_oad,
    QtyIni = oaLine.QuantiteIni_oad,
    QtyProd = oaLine.QuantiteProd_oad,
    QtyReserve = oaLine.QuantiteRes_oad,
    QtyAchat = oaLine.QuantiteAchat_oad,
    QtyRecue = oaLine.QuantiteRecue_oad,
    ---
    QteProduiteAct_oad,
    QteRequise_ST_oad,
    QteSaisie_ST_oad
FROM dbo.AssemblageOrdreListe oa
JOIN dbo.AssemblageOrdreDetail oaLine ON oaLine.NoOrdreAss_oad = oa.NoOrdreAss_oa
WHERE 1=1
    AND oa.NoOrdreAss_oa = @OaNo
    AND oaLine.NoElem_oad = @PrNumber;


SELECT prod.*
    -- OA = NoOrdreAss_qte,
    -- PrNumber = prod.NoElem_qte,
    -- Date = prod.Date_qte,
    -- DateCree = prod.DateCree_qte,
    -- Quantite = prod.Quantite_qte,
    -- QuantitePro = prod.QuantitePro_qte,
    -- Coutant = prod.Coutant_qte,
    -- Unite = prod.Unite_qte,
    -- Entrepot = prod.Entrepot_qte,
    -- Auteur = prod.NoAuteur_qte
FROM dbo.AssemblageOrdreListe oa
JOIN dbo.AssemblageOrdreDetail oaLine ON oaLine.NoOrdreAss_oad = oa.NoOrdreAss_oa
JOIN dbo.AssemblageOrdreProduit prod ON prod.NodeIdOad_qte = oaLine.NoSeq_oad
WHERE 1=1
    AND oa.NoOrdreAss_oa = @OaNo
    AND oaLine.NoElem_oad = @PrNumber;