# Wappler HTML to PDF - ASP.NET Version

Convert HTML content to PDF files in your Wappler ASP.NET projects using PuppeteerSharp (Chromium-based rendering).

## Overview

This is the ASP.NET/.NET Core port of the Wappler HTML to PDF extension. It provides the same functionality as the Node.js version but for ASP.NET projects.

## Features

- ✅ Convert HTML to PDF with high-fidelity rendering
- ✅ Support for multiple page formats (A3, A4, A5, Letter, Legal, Tabloid)
- ✅ Portrait and landscape orientations
- ✅ Customizable margins
- ✅ Headers and footers support
- ✅ Print background graphics
- ✅ Wait for specific selectors or time delays
- ✅ Custom save paths or temporary storage
- ✅ Scale control for rendering

## Requirements

- **Wappler** with ASP.NET support
- **.NET Core 3.1** or higher (or .NET 5+)
- **PuppeteerSharp** NuGet package (version 11.0.0 or higher)

## Installation

### Method 1: NuGet Package Manager (Recommended)

1. Open your Wappler ASP.NET project
2. Open the NuGet Package Manager Console
3. Run:
   ```
   Install-Package PuppeteerSharp -Version 11.0.0
   ```

### Method 2: .csproj File

Add this to your `.csproj` file:

```xml
<ItemGroup>
  <PackageReference Include="PuppeteerSharp" Version="11.0.0" />
</ItemGroup>
```

Then run:
```
dotnet restore
```

### Wappler Integration

1. Copy `html2pdf.cs` to your project's `ServerConnect/Modules` folder
2. Copy `html2pdf-aspnet.hjson` to your project's `ServerConnect/Modules` folder
3. Restart Wappler to load the new module

## First Run - Chromium Download

**Important**: On first use, PuppeteerSharp will automatically download Chromium (~150MB). This happens automatically but requires:

- Internet connection
- Write permissions to the application directory
- Time (2-5 minutes depending on connection speed)

The download only happens once. Subsequent uses will be much faster.

### Pre-downloading Chromium (Optional)

To avoid delays on first production use, you can pre-download Chromium:

```csharp
// Add this to your application startup
var browserFetcher = new BrowserFetcher();
await browserFetcher.DownloadAsync();
```

## Usage in Server Connect

### Basic Example

```json
{
  "name": "generatePDF",
  "module": "html2pdf",
  "action": "html2pdf",
  "options": {
    "html": "<h1>Hello World</h1><p>This is a PDF document.</p>",
    "filename": "hello.pdf"
  }
}
```

### Complete Example with All Options

```json
{
  "name": "generatePDF",
  "module": "html2pdf",
  "action": "html2pdf",
  "options": {
    "html": "{{htmlContent}}",
    "filename": "invoice-{{invoiceNumber}}.pdf",
    "path": "uploads/invoices/invoice-{{invoiceNumber}}.pdf",
    "format": "A4",
    "landscape": false,
    "marginTop": "20mm",
    "marginRight": "15mm",
    "marginBottom": "20mm",
    "marginLeft": "15mm",
    "printBackground": true,
    "scale": "1",
    "displayHeaderFooter": true,
    "headerTemplate": "<div style='font-size:10px; text-align:center; width:100%;'>Invoice #{{invoiceNumber}}</div>",
    "footerTemplate": "<div style='font-size:10px; text-align:center; width:100%;'>Page <span class='pageNumber'></span> of <span class='totalPages'></span></div>",
    "waitForSelector": ".invoice-ready",
    "waitTime": "1000"
  }
}
```

## API Options

### Required

| Option | Type | Description |
|--------|------|-------------|
| `html` | string | The HTML content to convert to PDF |

### Optional

| Option | Type | Default | Description |
|--------|------|---------|-------------|
| `filename` | string | `document.pdf` | Name of the generated PDF file |
| `path` | string | `null` | Custom save path (e.g., `uploads/pdfs/file.pdf`) |
| `format` | string | `A4` | Page format: A3, A4, A5, Letter, Legal, Tabloid |
| `landscape` | boolean | `false` | Use landscape orientation |
| `marginTop` | string | `10mm` | Top margin (supports mm, cm, in, px) |
| `marginRight` | string | `10mm` | Right margin |
| `marginBottom` | string | `10mm` | Bottom margin |
| `marginLeft` | string | `10mm` | Left margin |
| `printBackground` | boolean | `true` | Print background graphics |
| `scale` | decimal | `1.0` | Scale of rendering (0.1 to 2) |
| `displayHeaderFooter` | boolean | `false` | Show header/footer |
| `headerTemplate` | string | `""` | HTML template for header |
| `footerTemplate` | string | `""` | HTML template for footer |
| `preferCSSPageSize` | boolean | `false` | Use CSS-defined page size |
| `waitForSelector` | string | `null` | CSS selector to wait for |
| `waitTime` | integer | `0` | Additional wait time in milliseconds |

## Return Value

The action returns an object with:

```json
{
  "path": "/temp/pdfs/document_1234567890.pdf",
  "filename": "document_1234567890.pdf",
  "size": 45678
}
```

## Advanced Examples

### Generate Invoice PDF

```json
{
  "name": "invoicePDF",
  "module": "html2pdf",
  "action": "html2pdf",
  "options": {
    "html": "<!DOCTYPE html><html><head><style>body{font-family:Arial;padding:20px;}.invoice-header{text-align:center;border-bottom:2px solid #333;padding-bottom:10px;}</style></head><body><div class='invoice-header'><h1>INVOICE</h1><p>Invoice #: {{invoice.id}}</p></div><table><tr><th>Item</th><th>Qty</th><th>Price</th></tr>{{invoice.items}}</table><div class='total'>Total: ${{invoice.total}}</div></body></html>",
    "filename": "invoice-{{invoice.id}}.pdf",
    "path": "uploads/invoices/{{invoice.year}}/invoice-{{invoice.id}}.pdf",
    "format": "Letter",
    "marginTop": "25mm",
    "displayHeaderFooter": true,
    "headerTemplate": "<div style='font-size:10px;width:100%;text-align:center;'>Company Name - Invoice</div>",
    "footerTemplate": "<div style='font-size:10px;width:100%;text-align:center;'>Page <span class='pageNumber'></span> of <span class='totalPages'></span></div>"
  }
}
```

### Wait for Dynamic Content

```json
{
  "name": "reportPDF",
  "module": "html2pdf",
  "action": "html2pdf",
  "options": {
    "html": "<!DOCTYPE html><html><head><script>setTimeout(() => { document.body.classList.add('ready'); }, 500);</script></head><body><div id='content'>Loading...</div></body></html>",
    "waitForSelector": ".ready",
    "waitTime": "500"
  }
}
```

## Deployment Considerations

### Server Requirements

1. **Memory**: Chromium requires significant memory (recommend 1GB+ available)
2. **CPU**: Multi-core recommended for concurrent PDF generation
3. **Disk Space**: ~200MB for Chromium binaries
4. **Permissions**: Write access to temp directory and custom save paths

### IIS Configuration

If deploying to IIS, ensure:

1. Application pool has sufficient memory limits
2. Request timeout is increased for large PDFs:
   ```xml
   <system.web>
     <httpRuntime executionTimeout="300" />
   </system.web>
   ```
3. Application pool identity has file write permissions

### Azure App Service

For Azure deployment:

1. Use at least **B1** tier or higher (not F1 free tier)
2. Set application setting:
   ```
   PUPPETEER_EXECUTABLE_PATH = /home/site/wwwroot/.local-chromium/linux-*/chrome-linux/chrome
   ```
3. Consider using Azure Functions for serverless PDF generation

### Docker

Example Dockerfile for ASP.NET with PuppeteerSharp:

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:6.0

# Install Chromium dependencies
RUN apt-get update && apt-get install -y \
    libnss3 \
    libatk-bridge2.0-0 \
    libdrm2 \
    libxkbcommon0 \
    libgbm1 \
    libasound2 \
    libxrandr2 \
    libxcomposite1 \
    libxdamage1 \
    libxfixes3 \
    libpango-1.0-0 \
    libcairo2 \
    && rm -rf /var/lib/apt/lists/*

COPY publish /app
WORKDIR /app
ENTRYPOINT ["dotnet", "YourApp.dll"]
```

## Troubleshooting

### Issue: Chromium Download Fails

**Solution**: Ensure internet connectivity and write permissions. Manually download:
```csharp
var browserFetcher = new BrowserFetcher();
await browserFetcher.DownloadAsync(BrowserFetcher.DefaultChromiumRevision);
```

### Issue: Out of Memory

**Solution**: 
- Reduce concurrent PDF generation
- Increase server memory
- Process PDFs in background jobs

### Issue: Fonts Not Rendering

**Solution**: Include web fonts or install system fonts:
```html
<link href="https://fonts.googleapis.com/css2?family=Roboto&display=swap" rel="stylesheet">
```

### Issue: Images Not Loading

**Solution**: Use absolute URLs or base64-encoded images:
```html
<img src="https://example.com/image.jpg">
<!-- or -->
<img src="data:image/png;base64,iVBORw0K...">
```

### Issue: PDF Generation Times Out

**Solution**: Increase timeout and optimize HTML:
```csharp
// In your startup configuration
services.Configure<KestrelServerOptions>(options =>
{
    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(5);
});
```

## Performance Optimization

1. **Reuse Browser Instances**: Consider singleton pattern for high-volume scenarios
2. **Optimize HTML**: Minimize CSS/JS, use efficient selectors
3. **Image Optimization**: Compress images before embedding
4. **Lazy Loading**: Generate PDFs asynchronously in background
5. **Caching**: Cache frequently generated PDFs

## Comparison: Node.js vs ASP.NET

| Feature | Node.js Version | ASP.NET Version |
|---------|----------------|-----------------|
| Dependencies | Puppeteer npm | PuppeteerSharp NuGet |
| Runtime | Node.js | .NET Core/.NET 5+ |
| Performance | ~Equal | ~Equal |
| Memory Usage | ~Equal | ~Equal |
| Binary Size | ~150MB | ~150MB |
| Type Safety | No | Yes (C#) |
| Integration | Node projects | ASP.NET projects |

## License

Same license as the original package. See LICENSE.md file.

## Support

For issues specific to the ASP.NET version, please provide:
- .NET version
- PuppeteerSharp version
- Server environment (IIS, Azure, Docker, etc.)
- Error messages and stack traces

## Version History

- **1.0.0** - Initial ASP.NET port with full feature parity

## Credits

ASP.NET port of the Wappler HTML to PDF extension.
Original Node.js version uses Puppeteer.
ASP.NET version uses PuppeteerSharp by Darío Kondratiuk.
