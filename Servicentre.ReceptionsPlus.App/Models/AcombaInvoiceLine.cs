using AcoSDK;

namespace Servicentre.ReceptionsPlus.App; 
public class AcombaInvoiceLine {
    public int CardPos { get; set; }
    public int ILStatus { get; set; }
    public int ILUnique { get; set; }
    public int ILUniqueUser { get; set; }
    public DateTime ILTimeModified { get; set; }
    public int ILInvoicingCP { get; set; }
    public int ILInvoicingUnique { get; set; }
    public int ILCustomerSupplierCP { get; set; }
    public int ILCharterCP { get; set; }
    public int ILProductGroupCP { get; set; }
    public int ILProductCP { get; set; }
    public string ILProductNumber { get; set; }
    public int ILProductItemCP { get; set; }
    //public string ILProductItemCategory { get; set; }
    //public string ILProductItemDescriptor { get; set; }
    public int ILProductSupplierCP { get; set; }
    public int ILProjectCP { get; set; }
    public string ILProjectNumber { get; set; }
    public InvoicingLineType ILType { get; set; }
    public int ILLineNumber { get; set; }
    public string ILDescription { get; set; }
    public double ILInvoicedQty { get; set; }
    public double ILOrderedQty { get; set; }
    public double ILPriceBeforeDiscount { get; set; }
    public int ILDiscountPercent { get; set; }
    public PriceLevel ILDiscountPriceLevel { get; set; }
    public double ILSellingPrice { get; set; }
    public double ILTotalAmount { get; set; }
    public double ILCost { get; set; }
    public int ILPriceList { get; set; }
    public int ILKeepBO { get; set; }
    public int ILAlreadyInvoiced { get; set; }
    public int ILBypassPrinting { get; set; }
    public int ILDepositPresent { get; set; }
    //public int ILTaxLineRate { get; set; }
    public int ILIsQuantity { get; set; }
    public DateTime ILDate { get; set; }
    public double ILPostingAmount { get; set; }
    public int ILArchived { get; set; }
    //public double ILUnitTaxAmount { get; set; }
    public int ILProductCPLinkedToSerialNumber { get; set; }
    public SerialType ILSerialNumberType { get; set; }
    public string ILCustomerSupplierNumber { get; set; }
    public int ILCharterNumber { get; set; }
    public int ILProductGroupNumber { get; set; }

    public AcombaInvoiceLine() { }
    public AcombaInvoiceLine(AcoSDK.InvoicingLine il) {
        CardPos = il.CardPos;
        ILStatus = il.ILStatus;
        ILUnique = il.ILUnique;
        ILUniqueUser = il.ILUniqueUser;
        ILTimeModified = il.ILTimeModified;
        ILInvoicingCP = il.ILInvoicingCP;
        ILInvoicingUnique = il.ILInvoicingUnique;
        ILCustomerSupplierCP = il.ILCustomerSupplierCP;
        ILCharterCP = il.ILCharterCP;
        ILProductGroupCP = il.ILProductGroupCP;
        ILProductCP = il.ILProductCP;
        ILProductNumber = il.ILProductNumber;
        ILProductItemCP = il.ILProductItemCP;
        //ILProductItemCategory = il.ILProductItemCategory;
        //ILProductItemDescriptor = il.ILProductItemDescriptor;
        ILProductSupplierCP = il.ILProductSupplierCP;
        ILProjectCP = il.ILProjectCP;
        ILProjectNumber = il.ILProjectNumber;
        ILType = il.ILType;
        ILLineNumber = il.ILLineNumber;
        ILDescription = il.ILDescription;
        ILInvoicedQty = il.ILInvoicedQty;
        ILOrderedQty = il.ILOrderedQty;
        ILPriceBeforeDiscount = il.ILPriceBeforeDiscount;
        ILDiscountPercent = il.ILDiscountPercent;
        ILDiscountPriceLevel = il.ILDiscountPriceLevel;
        ILSellingPrice = il.ILSellingPrice;
        ILTotalAmount = il.ILTotalAmount;
        ILCost = il.ILCost;
        ILPriceList = il.ILPriceList;
        ILKeepBO = il.ILKeepBO;
        ILAlreadyInvoiced = il.ILAlreadyInvoiced;
        ILBypassPrinting = il.ILBypassPrinting;
        ILDepositPresent = il.ILDepositPresent;
        //ILTaxLineRate = il.ILTaxLineRate;
        ILIsQuantity = il.ILIsQuantity;
        ILDate = il.ILDate;
        ILPostingAmount = il.ILPostingAmount;
        ILArchived = il.ILArchived;
        //ILUnitTaxAmount = il.ILUnitTaxAmount;
        ILProductCPLinkedToSerialNumber = il.ILProductCPLinkedToSerialNumber;
        ILSerialNumberType = il.ILSerialNumberType;
        ILCustomerSupplierNumber = il.ILCustomerSupplierNumber;
        ILCharterNumber = il.ILCharterNumber;
        ILProductGroupNumber = il.ILProductGroupNumber;
    }
}
