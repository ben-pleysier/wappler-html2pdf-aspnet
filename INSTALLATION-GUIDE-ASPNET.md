# ASP.NET Installation & Setup Guide

Complete step-by-step guide to install and use the HTML to PDF module in your Wappler ASP.NET project.

## Prerequisites

- Wappler with ASP.NET support
- .NET Core 3.1 or higher (or .NET 5/6/7/8)
- NuGet Package Manager

## Installation Steps

### Step 1: Install PuppeteerSharp NuGet Package

Choose one of these methods:

#### Method A: Visual Studio NuGet Package Manager

1. Right-click on your project in Solution Explorer
2. Select "Manage NuGet Packages"
3. Search for "PuppeteerSharp"
4. Install version 11.0.0 or higher

#### Method B: Package Manager Console

```powershell
Install-Package PuppeteerSharp -Version 11.0.0
```

#### Method C: .NET CLI

```bash
dotnet add package PuppeteerSharp --version 11.0.0
```

#### Method D: Edit .csproj Directly

Add this to your `.csproj` file:

```xml
<ItemGroup>
  <PackageReference Include="PuppeteerSharp" Version="11.0.0" />
</ItemGroup>
```

Then restore packages:
```bash
dotnet restore
```

### Step 2: Copy Module Files to Your Project

Copy these files from the extension to your Wappler project:

```
Your-Wappler-Project/
└── ServerConnect/
    └── Modules/
        ├── html2pdf.cs                    (Main module - WITH context)
        ├── html2pdf-standalone.cs         (Alternative - NO context)
        ├── IServerConnectContext.cs       (Helper interface)
        └── html2pdf-aspnet.hjson          (Wappler UI definition)
```

**Choose ONE implementation:**
- Use `html2pdf.cs` if Wappler provides the `IServerConnectContext` interface
- Use `html2pdf-standalone.cs` if you want a self-contained implementation

### Step 3: Verify Installation

1. Restart Wappler
2. Open or create a Server Connect action
3. Look for "Document Conversions" group in the available actions
4. You should see "HTML to PDF" action

### Step 4: Configure Application (Optional)

#### For IIS Deployment

Add to `web.config`:

```xml
<configuration>
  <system.web>
    <httpRuntime executionTimeout="300" maxRequestLength="51200" />
  </system.web>
  <system.webServer>
    <security>
      <requestFiltering>
        <requestLimits maxAllowedContentLength="52428800" />
      </requestFiltering>
    </security>
  </system.webServer>
</configuration>
```

#### For Kestrel (Development)

Add to `Program.cs` or `Startup.cs`:

```csharp
services.Configure<KestrelServerOptions>(options =>
{
    options.Limits.MaxRequestBodySize = 52428800; // 50MB
    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
});
```

### Step 5: First Run - Chromium Download

**Important**: The first time you use the module, it will download Chromium (~150MB).

#### Pre-download Chromium (Recommended for Production)

Add this to your application startup:

```csharp
// In Startup.cs or Program.cs
public async Task ConfigureChromium()
{
    try
    {
        Console.WriteLine("Downloading Chromium for PuppeteerSharp...");
        var browserFetcher = new BrowserFetcher();
        await browserFetcher.DownloadAsync();
        Console.WriteLine("Chromium downloaded successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Failed to download Chromium: {ex.Message}");
    }
}
```

Call this method during application startup:

```csharp
public static async Task Main(string[] args)
{
    var host = CreateHostBuilder(args).Build();
    
    // Pre-download Chromium
    await new Startup().ConfigureChromium();
    
    await host.RunAsync();
}
```

## Quick Start Usage

### Example 1: Simple PDF Generation

Create a Server Connect action (`/api/generate-simple-pdf`):

```json
{
  "meta": {
    "$_POST": [
      {
        "type": "text",
        "name": "content"
      }
    ]
  },
  "exec": {
    "steps": [
      {
        "name": "generatePDF",
        "module": "html2pdf",
        "action": "html2pdf",
        "options": {
          "html": "<html><body><h1>{{$_POST.content}}</h1></body></html>",
          "filename": "simple.pdf"
        },
        "output": true
      }
    ]
  }
}
```

Test with:
```bash
curl -X POST http://localhost:5000/api/generate-simple-pdf \
  -H "Content-Type: application/json" \
  -d '{"content": "Hello World"}'
```

Response:
```json
{
  "generatePDF": {
    "path": "/temp/pdfs/simple_1234567890.pdf",
    "filename": "simple_1234567890.pdf",
    "size": 12345
  }
}
```

### Example 2: Invoice PDF with Custom Path

```json
{
  "meta": {
    "$_GET": [
      {"type": "number", "name": "invoice_id"}
    ]
  },
  "exec": {
    "steps": [
      {
        "name": "getInvoice",
        "module": "dbconnector",
        "action": "single",
        "options": {
          "connection": "db",
          "sql": {
            "query": "SELECT * FROM invoices WHERE id = {{$_GET.invoice_id}}"
          }
        }
      },
      {
        "name": "generateInvoicePDF",
        "module": "html2pdf",
        "action": "html2pdf",
        "options": {
          "html": "<!DOCTYPE html><html><head><style>body{font-family:Arial;padding:40px;}.invoice-header{text-align:center;border-bottom:2px solid #333;padding-bottom:20px;margin-bottom:30px;}table{width:100%;border-collapse:collapse;}th,td{padding:10px;text-align:left;border-bottom:1px solid #ddd;}.total{text-align:right;font-size:24px;font-weight:bold;margin-top:30px;}</style></head><body><div class='invoice-header'><h1>INVOICE</h1><p>Invoice #: {{getInvoice.invoice_number}}</p><p>Date: {{getInvoice.invoice_date}}</p></div><table><tr><th>Description</th><th>Quantity</th><th>Price</th><th>Total</th></tr><tr><td>{{getInvoice.description}}</td><td>{{getInvoice.quantity}}</td><td>${{getInvoice.price}}</td><td>${{getInvoice.total}}</td></tr></table><div class='total'>Total: ${{getInvoice.total}}</div></body></html>",
          "filename": "invoice-{{getInvoice.invoice_number}}.pdf",
          "path": "uploads/invoices/{{getInvoice.year}}/invoice-{{getInvoice.invoice_number}}.pdf",
          "format": "Letter",
          "marginTop": "25mm",
          "displayHeaderFooter": true,
          "headerTemplate": "<div style='font-size:10px;width:100%;text-align:center;padding:5px;'>Company Name - Invoice</div>",
          "footerTemplate": "<div style='font-size:10px;width:100%;text-align:center;padding:5px;'>Page <span class='pageNumber'></span> of <span class='totalPages'></span></div>"
        },
        "output": true
      }
    ]
  }
}
```

### Example 3: Using in Frontend

Create a button to generate and download PDF:

```html
<dmx-serverconnect id="generatePDF" 
  url="/api/generate-invoice" 
  dmx-param:invoice_id="invoice.id">
</dmx-serverconnect>

<button dmx-on:click="generatePDF.load()">
  Generate PDF
</button>

<!-- Display download link when ready -->
<div dmx-show="generatePDF.data.generateInvoicePDF">
  <a dmx-bind:href="generatePDF.data.generateInvoicePDF.path" 
     dmx-bind:download="generatePDF.data.generateInvoicePDF.filename">
    Download PDF ({{generatePDF.data.generateInvoicePDF.size}} bytes)
  </a>
</div>
```

## Testing

### Unit Test Example

```csharp
using Xunit;
using ServerConnect.Modules;
using System.Collections.Generic;
using System.Threading.Tasks;

public class Html2PdfTests
{
    [Fact]
    public async Task GeneratePDF_WithValidHtml_ReturnsPdfInfo()
    {
        // Arrange
        var options = new Dictionary<string, object>
        {
            { "html", "<h1>Test PDF</h1>" },
            { "filename", "test.pdf" }
        };

        // Act
        var result = await Html2PdfStandalone.Html2Pdf(options);
        var resultDict = result as Dictionary<string, object>;

        // Assert
        Assert.NotNull(resultDict);
        Assert.True(resultDict.ContainsKey("path"));
        Assert.True(resultDict.ContainsKey("filename"));
        Assert.True(resultDict.ContainsKey("size"));
    }
}
```

## Troubleshooting

### Issue: "Could not find PuppeteerSharp"

**Solution**: Verify NuGet package is installed:
```bash
dotnet list package
```

If not listed, install it:
```bash
dotnet add package PuppeteerSharp
```

### Issue: "Access Denied" When Saving PDF

**Solution**: Ensure the application has write permissions:
```bash
# Windows
icacls "C:\path\to\project\temp" /grant "IIS AppPool\YourAppPool:(OI)(CI)F"

# Or grant to current user
icacls "C:\path\to\project\temp" /grant "%USERNAME%:(OI)(CI)F"
```

### Issue: Chromium Download Fails

**Solution**: 
1. Check internet connection
2. Verify firewall isn't blocking the download
3. Manually specify download location:

```csharp
var browserFetcher = new BrowserFetcher(new BrowserFetcherOptions
{
    Path = Path.Combine(Directory.GetCurrentDirectory(), ".local-chromium")
});
await browserFetcher.DownloadAsync();
```

### Issue: PDF Generation is Slow

**Solution**:
1. Pre-download Chromium at startup (see Step 5)
2. Consider browser instance pooling for high-volume scenarios
3. Optimize HTML (minimize external resources)
4. Use background job processing for large PDFs

### Issue: Module Not Showing in Wappler

**Solution**:
1. Verify `html2pdf-aspnet.hjson` is in the correct location
2. Restart Wappler completely
3. Check the hjson file syntax is valid
4. Ensure `serverModel` is set to `['aspnet']`

## Performance Tips

1. **Warm-up Request**: Send a test PDF generation on app startup
2. **Resource Optimization**: Minimize external CSS/JS/images
3. **Async Processing**: Use background jobs for bulk PDF generation
4. **Caching**: Cache frequently generated PDFs
5. **Memory Management**: Dispose browser instances properly

## Security Considerations

1. **Path Traversal**: The module prevents `..` in paths
2. **Input Validation**: Always validate HTML input
3. **File Permissions**: Restrict write access to PDF directories only
4. **Resource Limits**: Set maximum PDF generation time/size
5. **Rate Limiting**: Implement rate limiting for PDF generation endpoints

## Next Steps

- Read the full [README-ASPNET.md](README-ASPNET.md) for advanced features
- Check deployment guides for your hosting environment
- Review performance optimization techniques
- Implement error handling and logging

## Support

For issues:
1. Check this guide's troubleshooting section
2. Verify all installation steps were followed
3. Test with a simple HTML example first
4. Check application logs for detailed error messages

## Version Compatibility

| Component | Version |
|-----------|---------|
| .NET Core | 3.1+ |
| .NET | 5.0+ |
| PuppeteerSharp | 11.0.0+ |
| Wappler | Latest with ASP.NET support |
