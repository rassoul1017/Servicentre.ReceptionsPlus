using AcoSDK;
using Microsoft.Extensions.Options;

namespace Servicentre.ReceptionsPlus.App.Acomba;

public class AcombaContext {
    /// <summary>
    /// Use a reference count to determine 
    /// when to close the company.
    /// </summary>
    static int _refCount = 0;
    static SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
    private readonly IOptions<AcoSdkSettings> _options;
    private readonly ILogger _logger;

    public AcombaX Aco { get; private set; }
    public AcoSDKX AcoSdk { get; private set; }
    public User User { get; private set; }
    public bool IsCompanyOpened { get; private set; }

    public AcombaContext(
        IOptions<AcoSdkSettings> options,
        ILogger logger
        ) {
        _options = options;
        _logger = logger;
    }

    public async Task OpenAsync() {
        var cancellationTokenSource = new CancellationTokenSource();
        await OpenAsync(cancellationTokenSource.Token);
    }


    public async Task OpenAsync(CancellationToken cancellationToken) {
        await _lock.WaitAsync(cancellationToken);
        try {
            _refCount += 1;
            if (IsCompanyOpened) return;
            var options = _options.Value;
            var dataDirPath = options.DataDirPath;
            var installDirPath = options.InstallDirPath;
            var username = options.UserName;
            var password = options.Password;
            _logger.LogDebug($"Acomba DataDir: {dataDirPath}");
            _logger.LogDebug($"Acomba InstallDir: {installDirPath}");
            _logger.LogDebug($"Acomba UserName: {username}");
            // ------------
            // Open company
            // ------------
            AcoSdk = new AcoSDKX();
            if (Aco is null)
                Aco = new AcombaX();
            var version = AcoSdk.VaVersionSDK;
            var error = AcoSdk.Start(version);
            CheckError("Version error", error);
            var exists = Aco.CompanyExists(dataDirPath) != 0;
            if (!exists) throw new AcombaException($"DataDir invalid: {dataDirPath}");
            error = Aco.OpenCompany(installDirPath, dataDirPath);
            CheckError("Can't open the company", error);
            // ------------
            // Login user
            // ------------
            User = new User();
            User.PKey_UsNumber = username;
            error = User.FindKey(1, true);
            CheckError($"Username not found: {username}", error);
            error = Aco.LogCurrentUser(User.Key_UsCardPos, password);
            CheckError("Login error", error);
            IsCompanyOpened = true;
        }
        catch { 
            _refCount -= 1; 
            throw; 
        }
        finally {
            _lock.Release();
        }
    }

    public async Task CloseAsync() {
        var cancellationTokenSource = new CancellationTokenSource();
        await CloseAsync(cancellationTokenSource.Token);
    }

    public async Task CloseAsync(CancellationToken cancellationToken) {
        await _lock.WaitAsync(cancellationToken);
        try {
            if (!IsCompanyOpened) return;
            _refCount -= 1;
            if (_refCount != 0) return;
            var errorCode = Aco.CloseCompany();
            CheckError("Error closing the company", errorCode);
            IsCompanyOpened = false;
        }
        finally {
            _lock.Release();
        }
    }

    private void CheckError(string message, int errorCode) {
        if (errorCode != 0) {
            var errorMessage = Aco.GetErrorMessage(errorCode);
            _logger.LogError(errorMessage);
            throw new AcombaException(message, errorCode, Aco.GetErrorMessage(errorCode));
        }
    }

    public async Task<Invoicing> GetInvoiceAsync(InvoicingType type, string invoiceNo, int receivableOffset) {
        await _lock.WaitAsync();
        try {
            var invoice = new Invoicing {
                Key_InInvoiceNumber = invoiceNo,
                Key_InInvoiceType = type,
                Key_InReceivableOffset = receivableOffset,
            };
            var error = invoice.FindKey(1, true);
            CheckError($"Error searching for invoice: {invoiceNo}", error);
            return invoice;
        }
        finally {
            _lock.Release();
        }
    }

    public async Task<InvoicingLine> GetInvoicingLineAsync(Invoicing invoice, int lineNo) {
        await _lock.WaitAsync();
        try {
            var invoiceLine = new InvoicingLine {
                Key_ILInvoicingCP = invoice.CardPos,
                Key_ILLineNumber = lineNo,
                Key_ILInvoicingUnique = invoice.InUnique
            };
            var error = invoiceLine.FindKey(6, true);
            CheckError($"Error searching invoiceLine: {lineNo}", error);
            return invoiceLine;
        }
        finally {
            _lock.Release();
        }
    }

    public async Task<Product> GetProductAsync(string prNumber) {
        await _lock.WaitAsync();
        try {
            var product = new Product { PKey_PrNumber = prNumber };
            var error = product.FindKey(1, true);
            CheckError($"Error searching product: {prNumber}", error);
            return product;
        }
        finally {
            _lock.Release();
        }
    }

    /// <summary>
    /// Add a productTrail entry to adjust the product's quantity in Acomba's inventory.
    /// </summary>
    /// <param name="productCP">Product's card position</param>
    /// <param name="qty">
    /// Relative qty to adjust the total qty.
    /// ie. can be positive or negative.
    /// </param>
    public async Task AddProductTrailAsync(
        int productCP, 
        double qty,
        string comment = "",
        double cost = 0,
        ProductTrailType traceType = ProductTrailType.Tr_Adjustment
    ) {
        await _lock.WaitAsync();
        try {
            var productTrail = new ProductTrail022 {
                PTTraceType = traceType,
                PTProductCP = productCP,
                PTQuantity = qty,
                PTComment = comment,
                PTCost = cost
            };
            var error = productTrail.AdjustQuantity();
            CheckError("Adding product trail", error);
        }
        finally {
            _lock.Release();
        }
    }

    public async Task AddPurchaseReceipt(InvoicingLine invoiceLine, double qty, double productPrice) {
        await _lock.WaitAsync();
        try {
            var error = invoiceLine.PurchaseReceipt(invoiceLine.CardPos, DateTime.Now, qty, productPrice);
            CheckError("Creating purchase receipt", error);
        }
        finally { 
            _lock.Release(); 
        }
    }
    
    public async Task Refresh(IBaseDataKey x) {
        await _lock.WaitAsync();
        try {
            var error = x.GetCard(x.CardPos);
            CheckError("Error refreshing entity", error);
        }
        finally {
            _lock.Release();
        }
    }

    public async Task Reserve(IBaseDataKey x) {
        await _lock.WaitAsync();
        try {
            var error = x.ReserveCard(x.CardPos);
            CheckError("Error reserving entity", error);
        }
        finally {
            _lock.Release();
        }
    }

    public async Task Free(IBaseDataKey x) {
        await _lock.WaitAsync();
        try {
            var error = x.FreeCard();
            CheckError("Error freeing entity", error);
        }
        finally {
            _lock.Release();
        }
    }
}