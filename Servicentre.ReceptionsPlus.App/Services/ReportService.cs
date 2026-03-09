using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using PuppeteerSharp.Media;
using PuppeteerSharp;
using Servicentre.ReceptionsPlus.App.Pages;
using Microsoft.Extensions.Options;
using Servicentre.ReceptionsPlus.App.Options;

namespace Servicentre.ReceptionsPlus.App.Services;

public class ReportService {
    private string _reportPrinterName;
    private string _labelPrinterName;
    private ILogger<ReportService> _logger;
    private readonly LinkGenerator _linkGenerator;
    private readonly IServer _server;
    private readonly IHttpClientFactory _httpClientFactory;

    public ReportService(
        IOptions<PrinterOptions> printerOptions,
        ILogger<ReportService> logger,
        LinkGenerator linkGenerator,
        IServer server,
        IHttpClientFactory httpClientFactory
        ) {
        _reportPrinterName = printerOptions.Value.ReportPrinter;
        _labelPrinterName = printerOptions.Value.LabelPrinter;
        _logger = logger;
        _linkGenerator = linkGenerator;
        _server = server;
        _httpClientFactory = httpClientFactory;
    }

    public async Task PrintRestockReportAsync(List<ProductInfo> products, int copies = 1) {
        var baseUri = GetBaseUri();
        var printUrl = _linkGenerator.GetUriByPage(
            page: "/ReportRestock",
            handler: null,
            values: null,
            scheme: baseUri.Scheme,
            host: HostString.FromUriComponent(baseUri)
        );
        var httpClient = _httpClientFactory.CreateClient("Internal");
        var response = await httpClient.PostAsJsonAsync(printUrl, products);
        var htmlReport = await response.Content.ReadAsStringAsync();
        response.EnsureSuccessStatusCode();
        await PrintHtmlAsync(
            htmlReport, 
            _reportPrinterName,
            width: 8.5M,
            height: 11M,
            copies: copies
        );
    }

    // --

    public async Task PrintReportForBacAsync(
        string referenceNumber,
        string description,
        string clientName,
        string managerName,
        int copies = 1
    ) {
        // Report bac supports both orientations: landscape, portrait.
        var landscape = true;
        var baseUri = GetBaseUri();
        var printUrl = _linkGenerator.GetUriByPage(
            page: "/ReportBac",
            handler: null,
            values: new {
                referenceNumber,
                description,
                clientName,
                managerName,
                landscape,
            },
            scheme: baseUri.Scheme,
            host: HostString.FromUriComponent(baseUri)
        );
        var httpClient = _httpClientFactory.CreateClient("Internal");
        var response = await httpClient.GetAsync(printUrl);
        response.EnsureSuccessStatusCode();
        var htmlReport = await response.Content.ReadAsStringAsync();
        await PrintHtmlAsync(
            htmlReport, 
            _reportPrinterName, 
            width: 8.5M,
            height: 11M,
            landscape: landscape, 
            copies: copies
        );
    }

    public async Task PrintLabelAsync(
        string referenceNo,
        string productNo,
        string location,
        double qty,
        string unitOfMeasure,
        int copies
    ) {
        try {
            var baseUri = GetBaseUri();
            var printUrl = _linkGenerator.GetUriByPage(
                page: "/ReportLabel", 
                handler: null,
                values: new {
                    referenceNo,
                    productNo,
                    location,
                    qty,
                    unitOfMeasure,
                    copies
                },
                scheme: baseUri.Scheme,
                host: HostString.FromUriComponent(baseUri)
            );
            var httpClient = _httpClientFactory.CreateClient("Internal");
            var response = await httpClient.GetAsync(printUrl);
            response.EnsureSuccessStatusCode();
            var htmlReport = await response.Content.ReadAsStringAsync();
            await PrintHtmlAsync(
                htmlReport, 
                _labelPrinterName, 
                width: (decimal)ReportLabelModel.PageWidth,
                height: (decimal)ReportLabelModel.PageHeight,
                landscape: false, 
                copies: copies
            );
        }
        catch (Exception ex) {
            _logger.LogError(ex, "Error printing label");
            throw;
        }
    }

    private Uri GetBaseUri() {
        var addresses = _server?.Features.Get<IServerAddressesFeature>();
        var addressesStr = addresses?.Addresses ?? Array.Empty<string>();
        var baseUrl = addressesStr.FirstOrDefault(x => x.StartsWith("https://")) ??
            addressesStr.FirstOrDefault(x => x.StartsWith("http://"));
        var baseUri = new Uri(baseUrl);
        return baseUri;
    }

    /// <summary>
    /// Print an (string) HTML document using the specified printer.
    /// </summary>
    private async Task PrintHtmlAsync(
        string htmlContent,
        string printerName,
        decimal width,
        decimal height,
        bool landscape = false,
        int copies = 1
    ) {
        try {
            // using var pdfStream = await GeneratePdfUsingWebView2(htmlContent, landscape, width, height);
            using var pdfStream = await GeneratePdfUsingPuppeteer(htmlContent, landscape, new PaperFormat(width: width, height: height));
            var pdfDoc = await Windows.Data.Pdf.PdfDocument.LoadFromStreamAsync(
                pdfStream.AsRandomAccessStream()
            );
            var pdfPrinter = new Rmg.PdfPrinting.PdfPrinter();
            await pdfPrinter.Print(printerName, pdfDoc, ticket: new System.Printing.PrintTicket() { 
                CopyCount = copies,
                PageOrientation = landscape ? System.Printing.PageOrientation.Landscape : System.Printing.PageOrientation.Portrait
            });
        }
        catch (Exception ex) {
            _logger.LogError(ex, "An error occured when trying to print");
            throw;
        }
    }

    private async Task<Stream> GeneratePdfUsingPuppeteer(
        string htmlContent,
        bool landscape,
        PaperFormat paperFormat,
        MarginOptions margins = null
    ) {
        var browserFetcher = new BrowserFetcher();

        var installedBrowser = browserFetcher.GetInstalledBrowsers().FirstOrDefault();
        if (installedBrowser is null) {
            installedBrowser = await browserFetcher.DownloadAsync(BrowserTag.Stable);
        }
        using var browser = await Puppeteer.LaunchAsync(new LaunchOptions {
            ExecutablePath = installedBrowser.GetExecutablePath(),
            Headless = true,
            Args = ["--no-sandbox"]
        });
        try {
            var page = await browser.NewPageAsync();
            await page.SetContentAsync(htmlContent);
            var options = new PdfOptions {
                Format = paperFormat,
                DisplayHeaderFooter = false,
                MarginOptions = margins ?? new MarginOptions {
                    Top = "0in",
                    Bottom = "0in",
                    Left = "0in",
                    Right = "0in"
                },
                Landscape = landscape
            };
            return await page.PdfStreamAsync(options);
        }
        finally {
            await browser.CloseAsync();
        }
    }
}