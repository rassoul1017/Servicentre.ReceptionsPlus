# Servicentre
- OnPurchaseOrder
	+ OADetail.QtyAchat += 1
	+ WarehouseProductQty.PurchasedQty += 1
	+ Product.PrQtyPurchasing += 1

- OnReception
	+ OADetail.QtyReserve += 1
	+ OADetail.QtyRecue += 1
	+ WarehouseProductQty.Qty += 1
	+ WarehouseProductQty.PurchasedQty -= 1
	+ Add ProductTrail
		- PTTraceType = 1 (achat)
		- PTInvoicingCP = {PoNo}
		- PTQuantity = 1
		-> Product.PrQtyOnHand += 1
		-> Product.PrQtyPurchasing -= 1
	+ Add WarehouseTransaction
		- RefNo: {PoNo}
		- RefType: 4 (reception)
		- Qty: 1
	+ Add dbo.Reception & dbo.Reception_Item
		- Qte_Achat = 1
		- Qte_Recept = 1
		- ID_ENTREPOT = {WhsId}
		- Ref_Job: n/a
		_ Ref_NOP: n/a
		- NoSeq_oad = {oaNo}
		- ...
- OnPickInAssemblyOrder
	+ Add OADetail trace:
		- Quantite = 1
		- DateCree = Now
		- Entrepot = {whsID}
	+ OADetail.QtyReserve -= 1
	+ WarehouseProductQty.Qty -= 1
	+ Add ProductTrail 
		- ...
	+ Add WarehouseTransaction
		- RefNo: {oaNo}
		- RefType: 5 (assemblage)