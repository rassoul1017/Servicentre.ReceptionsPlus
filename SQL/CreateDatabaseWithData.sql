CREATE TABLE dbo.MovementAction (
	[Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[Name] nvarchar(150) NOT NULL,
	[Description] varchar(max) NOT NULL
);

CREATE TABLE dbo.MovementReferenceType(
	[Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[Name] nvarchar(150) NOT NULL,
	[Description] nvarchar(150) NOT NULL
);


CREATE TABLE dbo.UserSession (
	[Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[UserId] int NOT NULL,
	[Username] nvarchar(150) NOT NULL,
	[Date] datetime NOT NULL DEFAULT(GetDate()),
	[StartTime] datetime NOT NULL DEFAULT(GetDate()),
	[EndTime] datetime NULL
);

CREATE TABLE dbo.InventoryMovement(
	[Id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[SessionId] int NOT NULL,
	[Time] time(7) NULL DEFAULT('00:00:00'),
	[StartTime] datetime NOT NULL DEFAULT(GetDate()),
	[EndTime] datetime NULL,
	CONSTRAINT FK_InventoryMovement_UserSession 
		FOREIGN KEY(SessionId)
		REFERENCES dbo.UserSession(Id)
);

CREATE TABLE dbo.InventoryMovementDetail (
	[Id] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[MovementId] [int] NOT NULL,
	[ActionId] [int] NOT NULL,
	[ReferenceNo] [nvarchar](100) NOT NULL,
	[ReferenceTypeId] [int] NOT NULL,
	[ProductNumber] [nvarchar](20) NOT NULL,
	[SupplierProductNumber] [nvarchar](20) NOT NULL,
	[ProductDescription] [nvarchar](90) NOT NULL,
	[Qty] [decimal](10, 4) NOT NULL,
	[OriginId] [int] NULL,
	[Origin] [varchar](150) NOT NULL,
	[DestinationId] [int] NULL,
	[Destination] [varchar](150) NOT NULL,
	CONSTRAINT FK_InventoryMovementDetail_InventoryMovement
		FOREIGN KEY(MovementId)
		REFERENCES dbo.InventoryMovement(Id),
	CONSTRAINT FK_InventoryMovementDetail_MovementAction
		FOREIGN KEY(ActionId)
		REFERENCES dbo.MovementAction(Id),
	CONSTRAINT FK_InventoryMovementDetail_MovementReferenceType
		FOREIGN KEY(ReferenceTypeId)
		REFERENCES dbo.MovementReferenceType(Id)
);

INSERT INTO dbo.MovementAction (Name, Description) 
VALUES
('Réception interne', 'Réception d''un produit en inventaire en but d''utilisation à l''interne'),
('Réception dans un O.A.', 'Réception d''un produit en inventaire pour utilisation dans un O.A'),
('Réception dans un Appel', 'Réception d''un produit en inventaire pour utilisation dans un Appel'),
('Remise en Inventaire - O.A.', 'Remise en inventaire d''un produit de O.A.'),
('Remise en Inventaire - Appel', 'Remise en inventaire d''un produit d''un Appel'),
('Collecte dans un O.A.', 'Déplacement d''un produit d''un inventaire vers un O.A.'),
('Collecte dans un Appel', 'Déplacement d''un produit d''un inventaire vers un Appel');

INSERT INTO dbo.MovementReferenceType 
VALUES
('PO', 'Numéro de PO du bon d''Achat'),
('Ordre d''Assemblage', 'Numéro de référence d''un Ordre d''Assemblage'),
('Appel', 'Numéro de référence d''un Appel');
