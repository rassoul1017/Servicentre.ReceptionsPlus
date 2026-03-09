using AcoSDK;
namespace Servicentre.ReceptionsPlus.App; 
public class AcombaInvoice {
    public int CardPos { get; set; }
    public int InStatus { get; set; }
    public int InUnique { get; set; }
    public int InUniqueUser { get; set; }
    public DateTime InTimeModified { get; set; }
    public int InCurrentDay { get; set; }
    public int InTransactionActive { get; set; }
    public int InAllPaid { get; set; }
    public int InArchived { get; set; }
    public InvoicingType InInvoiceType { get; set; }
    public TransARType InTransactionType { get; set; }
    public TransactionKind InSalePurchase { get; set; }
    public TermTypeAR InTermType { get; set; }
    public int InTermPercent { get; set; }
    public int InNumberOfDays { get; set; }
    public int InDueDays { get; set; }
    public int InNumberOfPayments { get; set; }
    public TermPeriodicityAR InPeriodicity { get; set; }
    public int InDaysBetweenPayments { get; set; }
    public int InFirstPayment { get; set; }
    public int InNumberOfSchedules { get; set; }
    //public DateTime InScheduleDate { get; set; }
    //public double InSchedulePercent { get; set; }
    public int InEqualPayments { get; set; }
    public int InReceivableOffset { get; set; }
    public int InCustomerSupplierCP { get; set; }
    public int InInvoicedToCP { get; set; }
    public int InSalesRepCP { get; set; }
    public int InCashierCP { get; set; }
    public int InTaxGroupCP { get; set; }
    public int InShippingCP { get; set; }
    public int InTerritoryCP { get; set; }
    public int InOrderCP { get; set; }
    public int InDepositIsPresent { get; set; }
    public PaymentARMode InDepositPaymentMode { get; set; }
    public double InWithdrawalAmount { get; set; }
    public DateTime InDate { get; set; }
    public DateTime InDateMax { get; set; }
    public DateTime InDateStatement { get; set; }
    public string InInvoiceNumber { get; set; }
    public string InAssociatedOrder { get; set; }
    public string InAssociatedBid { get; set; }
    public double InTransactionTotal { get; set; }
    public double InTransactionSubTotal { get; set; }
    public double InInvoiceTotal { get; set; }
    public double InInvoiceSubTotal { get; set; }
    public string InDescription { get; set; }
    public string InReference { get; set; }
    public string InName { get; set; }
    public string InCareOf { get; set; }
    public string InAddress { get; set; }
    public string InCity { get; set; }
    public string InPostalCode { get; set; }
    public string InISOCountryCode { get; set; }
    //public string InPhoneDescription { get; set; }
    //public string InPhoneNumber { get; set; }
    //public string InPhoneExtention { get; set; }
    public string InShipName { get; set; }
    public string InShipCareOf { get; set; }
    public string InShipAddress { get; set; }
    public string InShipCity { get; set; }
    public string InShipPostalCode { get; set; }
    public string InShipISOCountryCode { get; set; }
    //public string InShipPhoneDescription { get; set; }
    //public string InShipPhoneNumber { get; set; }
    //public string InShipPhoneExtention { get; set; }
    public int InIsInvoicePrinted { get; set; }
    public int InCustomerLanguage { get; set; }
    public int InOverTheCounterInvoice { get; set; }
    public int InProjectCP { get; set; }
    public string InTermDescription { get; set; }
    public double InChangeReturned { get; set; }
    public int InPrintedOnSalesSlip { get; set; }
    public DateTime InStartingDate { get; set; }
    public int InExcludeInvoicingPayment { get; set; }
    public int InSuspended { get; set; }
    public int InPriceList { get; set; }
    public int InMultiplePayment { get; set; }
    public string InCustomerSupplierNumber { get; set; }
    public string InInvoicedToNumber { get; set; }
    public int InSalesRepNumber { get; set; }
    public string InTaxGroupNumber { get; set; }
    public int InShippingNumber { get; set; }
    public int InTerritoryNumber { get; set; }
    public string InProjectNumber { get; set; }

    public AcombaInvoice() {}
    public AcombaInvoice(AcoSDK.Invoicing i) {
        CardPos = i.CardPos;
        InStatus = i.InStatus;
        InUnique = i.InUnique;
        InUniqueUser = i.InUniqueUser;
        InTimeModified = i.InTimeModified;
        InCurrentDay = i.InCurrentDay;
        InTransactionActive = i.InTransactionActive;
        InAllPaid = i.InAllPaid;
        InArchived = i.InArchived;
        InInvoiceType = i.InInvoiceType;
        InTransactionType = i.InTransactionType;
        InSalePurchase = i.InSalePurchase;
        InTermType = i.InTermType;
        InTermPercent = i.InTermPercent;
        InNumberOfDays = i.InNumberOfDays;
        InDueDays = i.InDueDays;
        InNumberOfPayments = i.InNumberOfPayments;
        InPeriodicity = i.InPeriodicity;
        InDaysBetweenPayments = i.InDaysBetweenPayments;
        InFirstPayment = i.InFirstPayment;
        InNumberOfSchedules = i.InNumberOfSchedules;
        //InScheduleDate = i.InScheduleDate;
        //InSchedulePercent = i.InSchedulePercent;
        InEqualPayments = i.InEqualPayments;
        InReceivableOffset = i.InReceivableOffset;
        InCustomerSupplierCP = i.InCustomerSupplierCP;
        InInvoicedToCP = i.InInvoicedToCP;
        InSalesRepCP = i.InSalesRepCP;
        InCashierCP = i.InCashierCP;
        InTaxGroupCP = i.InTaxGroupCP;
        InShippingCP = i.InShippingCP;
        InTerritoryCP = i.InTerritoryCP;
        InOrderCP = i.InOrderCP;
        InDepositIsPresent = i.InDepositIsPresent;
        InDepositPaymentMode = i.InDepositPaymentMode;
        InWithdrawalAmount = i.InWithdrawalAmount;
        InDate = i.InDate;
        InDateMax = i.InDateMax;
        InDateStatement = i.InDateStatement;
        InInvoiceNumber = i.InInvoiceNumber;
        InAssociatedOrder = i.InAssociatedOrder;
        InAssociatedBid = i.InAssociatedBid;
        InTransactionTotal = i.InTransactionTotal;
        InTransactionSubTotal = i.InTransactionSubTotal;
        InInvoiceTotal = i.InInvoiceTotal;
        InInvoiceSubTotal = i.InInvoiceSubTotal;
        InDescription = i.InDescription;
        InReference = i.InReference;
        InName = i.InName;
        InCareOf = i.InCareOf;
        InAddress = i.InAddress;
        InCity = i.InCity;
        InPostalCode = i.InPostalCode;
        InISOCountryCode = i.InISOCountryCode;
        //InPhoneDescription = i.InPhoneDescription;
        //InPhoneNumber = i.InPhoneNumber;
        //InPhoneExtention = i.InPhoneExtention;
        InShipName = i.InShipName;
        InShipCareOf = i.InShipCareOf;
        InShipAddress = i.InShipAddress;
        InShipCity = i.InShipCity;
        InShipPostalCode = i.InShipPostalCode;
        InShipISOCountryCode = i.InShipISOCountryCode;
        //InShipPhoneDescription = i.InShipPhoneDescription;
        //InShipPhoneNumber = i.InShipPhoneNumber;
        //InShipPhoneExtention = i.InShipPhoneExtention;
        InIsInvoicePrinted = i.InIsInvoicePrinted;
        InCustomerLanguage = i.InCustomerLanguage;
        InOverTheCounterInvoice = i.InOverTheCounterInvoice;
        InProjectCP = i.InProjectCP;
        InTermDescription = i.InTermDescription;
        InChangeReturned = i.InChangeReturned;
        InPrintedOnSalesSlip = i.InPrintedOnSalesSlip;
        InStartingDate = i.InStartingDate;
        InExcludeInvoicingPayment = i.InExcludeInvoicingPayment;
        InSuspended = i.InSuspended;
        InPriceList = i.InPriceList;
        InMultiplePayment = i.InMultiplePayment;
        InCustomerSupplierNumber = i.InCustomerSupplierNumber;
        InInvoicedToNumber = i.InInvoicedToNumber;
        InSalesRepNumber = i.InSalesRepNumber;
        InTaxGroupNumber = i.InTaxGroupNumber;
        InShippingNumber = i.InShippingNumber;
        InTerritoryNumber = i.InTerritoryNumber;
        InProjectNumber = i.InProjectNumber;
    }
}
