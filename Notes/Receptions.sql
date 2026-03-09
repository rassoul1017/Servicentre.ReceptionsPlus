USE Newco;
DECLARE @OaNo nvarchar(100) = 'DEV';
DECLARE @PrNumber nvarchar(100) = 'GL-MT2500';
----------------------
-- Receptions
----------------------
DECLARE @ReceptionID int;
SELECT TOP 1 @ReceptionID = ID
FROM dbo.Receptions rec
WHERE rec.Date_Reception = Cast(GetDate() as date)
ORDER BY
    rec.Date_Reception DESC;

SELECT rec.*
FROM dbo.Receptions rec
WHERE rec.ID = @ReceptionID

SELECT
    recLine.*
FROM dbo.Receptions rec
JOIN dbo.Receptions_Items recLine ON recLine.ID_RECEPTION = rec.ID
WHERE rec.ID = @ReceptionID
