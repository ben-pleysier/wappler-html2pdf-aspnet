# ASP.NET Troubleshooting Guide

Quick solutions to common issues with the ASP.NET HTML to PDF module.

## 🔍 Issue Index

1. [Installation Issues](#installation-issues)
2. [Runtime Errors](#runtime-errors)
3. [Performance Issues](#performance-issues)
4. [File Permission Issues](#file-permission-issues)
5. [Deployment Issues](#deployment-issues)
6. [Rendering Issues](#rendering-issues)

---

## Installation Issues

### ❌ "Could not find package PuppeteerSharp"

**Symptoms**: Build fails with package not found error

**Solutions**:
```bash
# Solution 1: Install via CLI
dotnet add package PuppeteerSharp --version 11.0.0

# Solution 2: Restore packages
dotnet restore

# Solution 3: Clear NuGet cache
dotnet nuget locals all --clear
dotnet restore
```

**Verify installation**:
```bash
dotnet list package | findstr PuppeteerSharp
# Should show: PuppeteerSharp    11.0.0
```

### ❌ "Module not appearing in Wappler"

**Symptoms**: HTML to PDF action not in Wappler's action list

**Solutions**:
1. Verify file locations:
   ```
   YourProject/
   └── ServerConnect/
       └── Modules/
           ├── html2pdf.cs (or html2pdf-standalone.cs)
           └── html2pdf-aspnet.hjson
   ```

2. Check hjson file:
   - Open `html2pdf-aspnet.hjson`
   - Verify `serverModel: ['aspnet']` is present
   - Check for JSON syntax errors

3. **Restart Wappler completely** (close and reopen)

4. Clear Wappler cache (if exists)

### ❌ "The type or namespace name 'PuppeteerSharp' could not be found"

**Symptoms**: Compilation error referencing PuppeteerSharp

**Solutions**:
```bash
# Ensure package is installed
dotnet add package PuppeteerSharp

# Rebuild project
dotnet clean
dotnet build
```

---

## Runtime Errors

### ❌ "Failed to download Chromium"

**Symptoms**: First run fails with download error

**Solutions**:

**Solution 1 - Check Internet Connection**:
```bash
# Test connectivity
ping storage.googleapis.com
```

**Solution 2 - Manual Download**:
```csharp
// Add to application startup
var browserFetcher = new BrowserFetcher();
await browserFetcher.DownloadAsync(BrowserFetcher.DefaultChromiumRevision);
```

**Solution 3 - Use Custom Path**:
```csharp
var browserFetcher = new BrowserFetcher(new BrowserFetcherOptions
{
    Path = Path.Combine(Directory.GetCurrentDirectory(), ".chromium")
});
await browserFetcher.DownloadAsync();
```

**Solution 4 - Behind Proxy**:
```csharp
var browserFetcher = new BrowserFetcher(new BrowserFetcherOptions
{
    WebProxy = new WebProxy("http://proxy:8080")
});
```

### ❌ "Timeout waiting for browser to start"

**Symptoms**: Browser launch times out

**Solutions**:

**Solution 1 - Increase Timeout**:
```csharp
var browser = await Puppeteer.LaunchAsync(new LaunchOptions
{
    Timeout = 60000 // 60 seconds
});
```

**Solution 2 - Check Chromium Executable**:
```bash
# Verify Chromium is downloaded
dir .local-chromium /s
```

**Solution 3 - Add More Launch Args**:
```csharp
Args = new[]
{
    "--no-sandbox",
    "--disable-setuid-sandbox",
    "--disable-dev-shm-usage",
    "--disable-gpu",
    "--single-process" // Last resort - reduces memory isolation
}
```

### ❌ "Navigation failed: net::ERR_NAME_NOT_RESOLVED"

**Symptoms**: External resources (images, CSS) fail to load

**Solutions**:

**Solution 1 - Use Absolute URLs**:
```html
<!-- Wrong -->
<img src="/images/logo.png">

<!-- Correct -->
<img src="https://example.com/images/logo.png">
```

**Solution 2 - Use Base64 Images**:
```html
<img src="data:image/png;base64,iVBORw0KGgoAAAANS...">
```

**Solution 3 - Inline CSS**:
```html
<style>
  /* Inline all styles instead of external CSS */
</style>
```

---

## Performance Issues

### ❌ "PDF generation is slow"

**Symptoms**: Takes >5 seconds to generate PDF

**Solutions**:

**Solution 1 - Pre-download Chromium**:
```csharp
// At application startup
await new BrowserFetcher().DownloadAsync();
```

**Solution 2 - Optimize HTML**:
```html
<!-- Remove unnecessary resources -->
<!-- Minimize CSS/JS -->
<!-- Compress images -->
<!-- Use system fonts -->
```

**Solution 3 - Reduce Wait Times**:
```json
{
  "waitTime": 0,  // Reduce if possible
  "waitForSelector": null  // Remove if not needed
}
```

**Solution 4 - Browser Instance Pooling** (Advanced):
```csharp
// Reuse browser instances for multiple PDFs
// (Requires custom implementation)
```

### ❌ "Out of Memory" errors

**Symptoms**: Application crashes with OOM exception

**Solutions**:

**Solution 1 - Increase Memory Limits**:
```xml
<!-- IIS Application Pool -->
<applicationPools>
  <add name="YourAppPool">
    <recycling>
      <periodicRestart memory="2097152" />  <!-- 2GB -->
    </recycling>
  </add>
</applicationPools>
```

**Solution 2 - Limit Concurrent Requests**:
```csharp
// Use SemaphoreSlim to limit concurrent PDF generation
private static SemaphoreSlim _semaphore = new SemaphoreSlim(2); // Max 2 concurrent

await _semaphore.WaitAsync();
try
{
    // Generate PDF
}
finally
{
    _semaphore.Release();
}
```

**Solution 3 - Clean Up Resources**:
```csharp
// Always dispose browser properly
finally
{
    if (browser != null)
    {
        await browser.CloseAsync();
        browser.Dispose();
    }
}
```

---

## File Permission Issues

### ❌ "Access to the path is denied"

**Symptoms**: Cannot save PDF file

**Solutions**:

**Windows - Grant Permissions**:
```powershell
# For IIS
icacls "C:\path\to\project\temp" /grant "IIS AppPool\YourAppPool:(OI)(CI)F"

# For current user
icacls "C:\path\to\project\temp" /grant "%USERNAME%:(OI)(CI)F"

# For everyone (development only)
icacls "C:\path\to\project\temp" /grant "Everyone:(OI)(CI)F"
```

**Linux - Grant Permissions**:
```bash
# For web server user
sudo chown -R www-data:www-data /path/to/project/temp
sudo chmod -R 755 /path/to/project/temp

# Or more permissive (development only)
sudo chmod -R 777 /path/to/project/temp
```

**Verify Permissions**:
```csharp
// Test write access
try
{
    var testFile = Path.Combine(Directory.GetCurrentDirectory(), "temp", "test.txt");
    File.WriteAllText(testFile, "test");
    File.Delete(testFile);
    Console.WriteLine("Write permissions OK");
}
catch (Exception ex)
{
    Console.WriteLine($"No write permissions: {ex.Message}");
}
```

### ❌ "Directory not found"

**Symptoms**: PDF save fails because directory doesn't exist

**Solution**: Module automatically creates directories, but verify:
```csharp
// Ensure directory creation is working
var dir = Path.Combine(Directory.GetCurrentDirectory(), "temp", "pdfs");
if (!Directory.Exists(dir))
{
    Directory.CreateDirectory(dir);
}
```

---

## Deployment Issues

### ❌ "Works locally but not on server"

**Symptoms**: PDF generation works in development but fails in production

**Solutions**:

**Solution 1 - Install Dependencies (Linux)**:
```bash
# Ubuntu/Debian
sudo apt-get update
sudo apt-get install -y \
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
    libcairo2
```

**Solution 2 - IIS Configuration**:
```xml
<!-- web.config -->
<configuration>
  <system.web>
    <httpRuntime executionTimeout="300" />
  </system.web>
  <system.webServer>
    <applicationInitialization>
      <add initializationPage="/api/warmup" />
    </applicationInitialization>
  </system.webServer>
</configuration>
```

**Solution 3 - Azure App Service**:
```
# Application Settings
PUPPETEER_EXECUTABLE_PATH=/home/site/wwwroot/.local-chromium/linux-*/chrome-linux/chrome

# Use B1 tier or higher (not F1 free tier)
```

### ❌ "Chromium crashes on Docker"

**Symptoms**: Container crashes when generating PDF

**Solution - Dockerfile**:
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
    && rm -rf /var/lib/apt/lists/*

# Add more memory if needed
ENV PUPPETEER_ARGS="--disable-dev-shm-usage"

WORKDIR /app
COPY publish/ .
ENTRYPOINT ["dotnet", "YourApp.dll"]
```

---

## Rendering Issues

### ❌ "Fonts not displaying correctly"

**Symptoms**: PDF shows wrong fonts or boxes instead of characters

**Solutions**:

**Solution 1 - Use Web Fonts**:
```html
<link href="https://fonts.googleapis.com/css2?family=Roboto&display=swap" rel="stylesheet">
<style>
  body { font-family: 'Roboto', sans-serif; }
</style>
```

**Solution 2 - Install System Fonts (Server)**:
```bash
# Ubuntu/Debian
sudo apt-get install fonts-liberation fonts-dejavu

# Windows Server
# Install fonts via Fonts control panel
```

**Solution 3 - Embed Fonts in CSS**:
```css
@font-face {
  font-family: 'CustomFont';
  src: url(data:font/woff2;base64,...) format('woff2');
}
```

### ❌ "Images not showing in PDF"

**Symptoms**: Images appear as broken links

**Solutions**:

**Solution 1 - Use Absolute URLs**:
```html
<img src="https://example.com/image.jpg">
```

**Solution 2 - Base64 Encode Images**:
```html
<img src="data:image/jpeg;base64,/9j/4AAQSkZJRg...">
```

**Solution 3 - Wait for Images to Load**:
```json
{
  "waitTime": 1000,  // Wait 1 second for images
  "waitForSelector": "img"  // Wait for all images
}
```

### ❌ "CSS not applying"

**Symptoms**: PDF doesn't match HTML preview

**Solutions**:

**Solution 1 - Inline CSS**:
```html
<style>
  /* Put all styles in <style> tag instead of external CSS */
</style>
```

**Solution 2 - Wait for CSS to Load**:
```json
{
  "waitForSelector": "body.loaded",
  "printBackground": true
}
```

**Solution 3 - Check Print Media Query**:
```css
/* Avoid print-specific styles that hide content */
@media print {
  /* Be careful with display: none; */
}
```

---

## Diagnostic Tools

### Check Installation
```bash
# Verify .NET version
dotnet --version

# Verify package installation
dotnet list package

# Check Chromium download
dir .local-chromium /s  # Windows
ls -la .local-chromium  # Linux
```

### Test Basic Functionality
```csharp
// Simple test method
public async Task TestPdfGeneration()
{
    var options = new Dictionary<string, object>
    {
        { "html", "<h1>Test</h1>" },
        { "filename", "test.pdf" }
    };
    
    try
    {
        var result = await Html2PdfStandalone.Html2Pdf(options);
        Console.WriteLine($"Success: {result}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
        Console.WriteLine($"Stack: {ex.StackTrace}");
    }
}
```

### Enable Verbose Logging
```csharp
// Add detailed logging
var browser = await Puppeteer.LaunchAsync(new LaunchOptions
{
    Headless = true,
    LogProcess = true,  // Log browser process output
    DumpIO = true       // Log browser I/O
});
```

---

## Getting More Help

If none of these solutions work:

1. **Check Logs**: Review application logs for detailed error messages
2. **Check Version Compatibility**: Ensure .NET and PuppeteerSharp versions match requirements
3. **Simplify**: Test with minimal HTML to isolate the issue
4. **Search Issues**: Check PuppeteerSharp GitHub issues
5. **Ask Community**: Post on Wappler Community Forum with:
   - Exact error message
   - .NET version
   - PuppeteerSharp version
   - Deployment environment
   - Steps to reproduce

---

## Quick Reference

### Minimum Requirements
- .NET Core 3.1+ or .NET 5+
- PuppeteerSharp 11.0.0+
- 512MB RAM minimum
- 200MB disk space

### Common Launch Args
```csharp
Args = new[]
{
    "--no-sandbox",              // Required in Docker/restricted envs
    "--disable-setuid-sandbox",  // Required in Docker/restricted envs
    "--disable-dev-shm-usage",   // Prevents memory issues
    "--disable-gpu",             // Reduces resource usage
    "--single-process"           // Last resort for memory issues
}
```

### File Paths
```
temp/pdfs/          - Default temporary location
uploads/            - Common custom location
.local-chromium/    - Chromium binaries location
```

---

*Last Updated: 2024 - ASP.NET Version 1.0.0*
