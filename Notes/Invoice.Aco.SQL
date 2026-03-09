SELECT 
   inv.InTimeModified,
   inv.InDateStatement,
   inv.InDate,
   inv.InStartingDate,
   invLine.* 
FROM 
   Invoicing inv, 
   InvoicingLine invLine
WHERE 
   invLine.ILInvoicingCP = inv.RecCardPos
   AND inv.InDate = {d'2024-10-03'}
   AND invLine.ILProductNumber = 'GL-MT2500'
