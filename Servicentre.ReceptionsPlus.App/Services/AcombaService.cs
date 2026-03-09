using AcoSDK;
using Microsoft.Extensions.Options;

namespace Servicentre.ReceptionsPlus.App.Acomba {
    public class AcombaService {
        private readonly IOptions<AcoSdkSettings> _options;
        private readonly ILogger _logger;
        private static SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

        public AcombaService(
            IOptions<AcoSdkSettings> options,
            ILogger<AcombaService> logger
        ) {
            _options = options;
            _logger = logger;
        }

        public async Task<(OperationResult, AcombaProduct, AcombaInvoice, AcombaInvoiceLine)> ReceiveAsync(PurchaseOrder po, PurchaseOrderLine poLine) {
            await _lock.WaitAsync();
            try {
                using var staThread = new Noseratio.ThreadAffinity.ThreadWithAffinityContext(staThread: true, pumpMessages: true);
                return await staThread.Run(async () => {
                    try {
                        var acombaContext = new AcombaContext(_options, _logger);
                        await acombaContext.OpenAsync();
                        var invoice = await acombaContext.GetInvoiceAsync(InvoicingType.ITp_Purchase, po.Number, po.ReceivableOffset);
                        var invoiceLine = await acombaContext.GetInvoicingLineAsync(invoice, poLine.LineNumber);
                        var product = await acombaContext.GetProductAsync(invoiceLine.ILProductNumber);
                        await acombaContext.AddPurchaseReceipt(invoiceLine, poLine.QtyToMove, product.PrLastCost);
                        // Refresh objects since Acomba SDK
                        // doesn't automatically refresh them.
                        await acombaContext.Refresh(invoice);
                        await acombaContext.Refresh(invoiceLine);
                        await acombaContext.Refresh(product);
                        var acoProduct = new AcombaProduct(product);
                        var acoInvoice = new AcombaInvoice(invoice);
                        var acoInvoiceLine = new AcombaInvoiceLine(invoiceLine);
                        await acombaContext.CloseAsync();
                        return (
                            new OperationResult(true, "Reception successful"),
                            acoProduct,
                            acoInvoice,
                            acoInvoiceLine
                        );
                    }
                    catch (Exception ex) {
                        _logger.LogError(ex, "Error encountered in Acomba's STA thread");
                        throw;
                    }
                }, CancellationToken.None);
            }
            finally {
                _lock.Release();
            }
        }

        public async Task<(OperationResult, AcombaProduct)> AdjustProductQtyAsync(string productNumber, double qty, string comment) {
            await _lock.WaitAsync();
            try {
                using var staThread = new Noseratio.ThreadAffinity.ThreadWithAffinityContext(staThread: true, pumpMessages: true);
                return await staThread.Run(async () => {
                    var acombaContext = new AcombaContext(_options, _logger);
                    await acombaContext.OpenAsync();
                    var product = await acombaContext.GetProductAsync(productNumber);
                    await acombaContext.AddProductTrailAsync(
                        product.CardPos, 
                        qty: qty, 
                        comment: comment,
                        cost: product.PrLastCost,
                        traceType: ProductTrailType.Tr_Adjustment
                    );
                    await acombaContext.Refresh(product);
                    var acoProduct = new AcombaProduct(product);
                    await acombaContext.CloseAsync();
                    return (
                        new OperationResult(true, "Adjustment successful"),
                        acoProduct
                    );
                }, CancellationToken.None);
            }
            finally {
                _lock.Release();
            }
        }

        public async Task<(OperationResult, AcombaProduct)> GetProductAsync(string productNumber) {
            await _lock.WaitAsync();
            try {
                using var staThread = new Noseratio.ThreadAffinity.ThreadWithAffinityContext(staThread: true, pumpMessages: true);
                return await staThread.Run(async () => {
                    var acombaContext = new AcombaContext(_options, _logger);
                    await acombaContext.OpenAsync();
                    var product = await acombaContext.GetProductAsync(productNumber);
                    var acoProduct = new AcombaProduct(product);
                    await acombaContext.CloseAsync();
                    return (
                        new OperationResult(true, "Fetch successful"),
                        acoProduct
                    );
                }, CancellationToken.None);
            }
            finally {
                _lock.Release();
            }
        }

        public async Task<OperationResult> TestConnectionAsync() {
            await _lock.WaitAsync();
            try {
                using var staThread = new Noseratio.ThreadAffinity.ThreadWithAffinityContext(staThread: true, pumpMessages: true);
                return await staThread.Run(async () => {
                    var acombaContext = new AcombaContext(_options, _logger);
                    await acombaContext.OpenAsync();
                    await acombaContext.CloseAsync();
                    return new OperationResult(true, "Connection successful");
                }, CancellationToken.None);
            }
            finally { 
                _lock.Release();
            }
        }
    }
}
