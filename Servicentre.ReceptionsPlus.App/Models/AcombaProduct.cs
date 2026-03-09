using AcoSDK;
namespace Servicentre.ReceptionsPlus.App; 
public record AcombaProduct {
    public int CardPos { get; set; }
    public int PrStatus { get; set; }
    public int PrUnique { get; set; }
    public int PrUsed { get; set; }
    public int PrUniqueUser { get; set; }
    public DateTime PrTimeModified { get; set; }
    public int PrSegmentCP { get; set; }
    public int PrProductSegment { get; set; }
    public int PrTaxExceptionCP { get; set; }
    public int PrProductTaxException { get; set; }
    public int PrProductGroupCP { get; set; }
    public string PrNumber { get; set; }
    public string PrSortKey1 { get; set; }
    public string PrSortKey2 { get; set; }
    public string PrDescription1 { get; set; }
    public string PrDescription2 { get; set; }
    public string PrComments { get; set; }
    public string PrSequence { get; set; }
    public string PrUnitCode { get; set; }
    public string PrLongUnitCode { get; set; }
    public double PrMaximumQty { get; set; }
    public double PrReorderPoint { get; set; }
    public int PrDelivery { get; set; }
    public string PrLocation { get; set; }
    public double PrSellingPrice_0_1 { get; set; }
    //public double PrQuantityPrice { get; set; }
    //public double PrQtyForPrice { get; set; }
    public double PrLastCost { get; set; }
    public double PrAverageCost { get; set; }
    public int PrProductSuppliersCP { get; set; }
    public int PrBoAllowed { get; set; }
    public int PrProductBoAllowed { get; set; }
    public double PrQtyOnHand { get; set; }
    public double PrQtyOrdered { get; set; }
    public double PrQtyBidded { get; set; }
    public double PrQtyReserved { get; set; }
    public double PrQtyPurchasing { get; set; }
    public double PrDemoQty { get; set; }
    public double PrQtyUnderRepair { get; set; }
    public double PrTotalOnHand { get; set; }
    public double PrTotalOrdered { get; set; }
    public double PrTotalBidded { get; set; }
    public double PrTotalReserved { get; set; }
    public double PrTotalPurchasing { get; set; }
    public ProductStatusType PrProductStatus { get; set; }
    public DateTime PrForecastDate { get; set; }
    public DateTime PrAvailableDate { get; set; }
    public int PrActive { get; set; }
    public int PrHasSerialNumber { get; set; }
    public int PrSerialNumberRequired { get; set; }
    public int PrShowComment { get; set; }
    //public double PrQtySdk { get; set; }
    public int PrPrintCommentInTransactions { get; set; }
    public int PrProductGroupNumber { get; set; }
    public int PRSegmentNumber { get; set; }
    public int PrTaxExceptionNumber { get; set; }

    public AcombaProduct() {}
    public AcombaProduct(AcoSDK.Product p) {
        CardPos = p.CardPos;
        PrStatus = p.PrStatus;
        PrUnique = p.PrUnique;
        PrUsed = p.PrUsed;
        PrUniqueUser = p.PrUniqueUser;
        PrTimeModified = p.PrTimeModified;
        PrSegmentCP = p.PrSegmentCP;
        PrProductSegment = p.PrProductSegment;
        PrTaxExceptionCP = p.PrTaxExceptionCP;
        PrProductTaxException = p.PrProductTaxException;
        PrProductGroupCP = p.PrProductGroupCP;
        PrNumber = p.PrNumber;
        PrSortKey1 = p.PrSortKey[1];
        PrSortKey2 = p.PrSortKey[2];
        PrDescription1 = p.PrDescription[1];
        PrDescription2 = p.PrDescription[2];
        PrComments = p.PrComments;
        PrSequence = p.PrSequence;
        PrUnitCode = p.PrUnitCode;
        PrLongUnitCode = p.PrLongUnitCode;
        PrMaximumQty = p.PrMaximumQty;
        PrReorderPoint = p.PrReorderPoint;
        PrDelivery = p.PrDelivery;
        PrLocation = p.PrLocation;
        PrSellingPrice_0_1 = p.PrSellingPrice[0, 1];
        //PrQuantityPrice = p.PrQuantityPrice;
        //PrQtyForPrice = p.PrQtyForPrice;
        PrLastCost = p.PrLastCost;
        PrAverageCost = p.PrAverageCost;
        //PrProductSuppliersCP = p.PrProductSuppliersCP;
        PrBoAllowed = p.PrBoAllowed;
        PrProductBoAllowed = p.PrProductBoAllowed;
        PrQtyOnHand = p.PrQtyOnHand;
        PrQtyOrdered = p.PrQtyOrdered;
        PrQtyBidded = p.PrQtyBidded;
        PrQtyReserved = p.PrQtyReserved;
        PrQtyPurchasing = p.PrQtyPurchasing;
        PrDemoQty = p.PrDemoQty;
        PrQtyUnderRepair = p.PrQtyUnderRepair;
        PrTotalOnHand = p.PrTotalOnHand;
        PrTotalOrdered = p.PrTotalOrdered;
        PrTotalBidded = p.PrTotalBidded;
        PrTotalReserved = p.PrTotalReserved;
        PrTotalPurchasing = p.PrTotalPurchasing;
        PrProductStatus = p.PrProductStatus;
        PrForecastDate = p.PrForecastDate;
        PrAvailableDate = p.PrAvailableDate;
        PrActive = p.PrActive;
        PrHasSerialNumber = p.PrHasSerialNumber;
        PrSerialNumberRequired = p.PrSerialNumberRequired;
        PrShowComment = p.PrShowComment;
        //PrQtySdk = p.PrQtySdk;
        PrPrintCommentInTransactions = p.PrPrintCommentInTransactions;
        PrProductGroupNumber = p.PrProductGroupNumber;
        PRSegmentNumber = p.PRSegmentNumber;
        PrTaxExceptionNumber = p.PrTaxExceptionNumber;
    }
}
