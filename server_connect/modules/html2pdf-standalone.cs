using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PuppeteerSharp;
using PuppeteerSharp.Media;

namespace ServerConnect.Modules
{
    /// <summary>
    /// Standalone HTML to PDF conversion module using PuppeteerSharp
    /// This version works independently without requiring Wappler's IServerConnectContext
    /// </summary>
    public class Html2PdfStandalone
    {
        /// <summary>
        /// Convert HTML content to PDF
        /// </summary>
        public static async Task<object> Html2Pdf(IDictionary<string, object> options)
        {
            IBrowser browser = null;

            try
            {
                // Parse required options
                var html = ParseRequired<string>(options, "html", "HTML content is required");

                // Parse optional options with defaults
                var filename = ParseOptional<string>(options, "filename", "document.pdf");
                var format = ParseOptional<string>(options, "format", "A4");
                var landscape = ParseOptional<bool>(options, "landscape", false);
                var marginTop = ParseOptional<string>(options, "marginTop", "10mm");
                var marginRight = ParseOptional<string>(options, "marginRight", "10mm");
                var marginBottom = ParseOptional<string>(options, "marginBottom", "10mm");
                var marginLeft = ParseOptional<string>(options, "marginLeft", "10mm");
                var displayHeaderFooter = ParseOptional<bool>(options, "displayHeaderFooter", false);
                var headerTemplate = ParseOptional<string>(options, "headerTemplate", "");
                var footerTemplate = ParseOptional<string>(options, "footerTemplate", "");
                var printBackground = ParseOptional<bool>(options, "printBackground", true);
                var scale = ParseOptional<decimal>(options, "scale", 1.0m);
                var preferCSSPageSize = ParseOptional<bool>(options, "preferCSSPageSize", false);
                var waitForSelector = ParseOptional<string>(options, "waitForSelector", null);
                var waitTime = ParseOptional<int>(options, "waitTime", 0);

                // Parse optional custom output path
                var customPath = ParseOptional<string>(options, "path", null);

                string outputPath;
                string relativePath;

                if (!string.IsNullOrEmpty(customPath))
                {
                    // Clean the custom path and ensure it doesn't escape project directory
                    var cleanPath = customPath.TrimStart('/').Replace("..", "");

                    // Construct the final absolute path within project directory
                    var projectDir = Directory.GetCurrentDirectory();
                    var customDir = Path.Combine(projectDir, Path.GetDirectoryName(cleanPath));

                    // Create custom directory structure if it doesn't exist
                    if (!Directory.Exists(customDir))
                    {
                        Directory.CreateDirectory(customDir);
                    }

                    outputPath = Path.Combine(customDir, Path.GetFileName(cleanPath));
                    relativePath = "/" + cleanPath.Replace("\\", "/");
                }
                else
                {
                    // Create temp output directory if it doesn't exist
                    var tempDir = Path.Combine(Directory.GetCurrentDirectory(), "temp", "pdfs");
                    if (!Directory.Exists(tempDir))
                    {
                        Directory.CreateDirectory(tempDir);
                    }

                    // Generate unique filename
                    var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    var uniqueFilename = filename.Contains(".pdf")
                        ? filename.Replace(".pdf", $"_{timestamp}.pdf")
                        : $"{filename}_{timestamp}.pdf";

                    outputPath = Path.Combine(tempDir, uniqueFilename);
                    relativePath = $"/temp/pdfs/{uniqueFilename}";
                }

                // Download Chromium if not already downloaded
                var browserFetcher = new BrowserFetcher();
                await browserFetcher.DownloadAsync();

                // Launch browser
                browser = await Puppeteer.LaunchAsync(new LaunchOptions
                {
                    Headless = true,
                    Args = new[]
                    {
                        "--no-sandbox",
                        "--disable-setuid-sandbox",
                        "--disable-dev-shm-usage",
                        "--disable-gpu"
                    }
                });

                var page = await browser.NewPageAsync();

                // Set content
                await page.SetContentAsync(html, new NavigationOptions
                {
                    WaitUntil = new[] { WaitUntilNavigation.Networkidle0 }
                });

                // Wait for selector if specified
                if (!string.IsNullOrEmpty(waitForSelector))
                {
                    await page.WaitForSelectorAsync(waitForSelector, new WaitForSelectorOptions
                    {
                        Timeout = 30000
                    });
                }

                // Wait additional time if specified
                if (waitTime > 0)
                {
                    await Task.Delay(waitTime);
                }

                // Convert format string to PaperFormat
                var paperFormat = format.ToUpper() switch
                {
                    "A3" => PaperFormat.A3,
                    "A4" => PaperFormat.A4,
                    "A5" => PaperFormat.A5,
                    "LETTER" => PaperFormat.Letter,
                    "LEGAL" => PaperFormat.Legal,
                    "TABLOID" => PaperFormat.Tabloid,
                    _ => PaperFormat.A4
                };

                // PDF options
                var pdfOptions = new PdfOptions
                {
                    Format = paperFormat,
                    Landscape = landscape,
                    MarginOptions = new MarginOptions
                    {
                        Top = marginTop,
                        Right = marginRight,
                        Bottom = marginBottom,
                        Left = marginLeft
                    },
                    PrintBackground = printBackground,
                    Scale = scale,
                    PreferCSSPageSize = preferCSSPageSize
                };

                // Add header/footer if enabled
                if (displayHeaderFooter)
                {
                    pdfOptions.DisplayHeaderFooter = true;
                    pdfOptions.HeaderTemplate = string.IsNullOrEmpty(headerTemplate) ? "<div></div>" : headerTemplate;
                    pdfOptions.FooterTemplate = string.IsNullOrEmpty(footerTemplate) ? "<div></div>" : footerTemplate;
                }

                // Generate PDF
                await page.PdfAsync(outputPath, pdfOptions);

                // Get file stats
                var fileInfo = new FileInfo(outputPath);

                // Return relative path for web access
                return new Dictionary<string, object>
                {
                    { "path", relativePath },
                    { "filename", Path.GetFileName(outputPath) },
                    { "size", fileInfo.Length }
                };
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"PDF Generation Error: {ex.Message}");
                throw new Exception($"Failed to generate PDF: {ex.Message}");
            }
            finally
            {
                if (browser != null)
                {
                    await browser.CloseAsync();
                }
            }
        }

        #region Helper Methods

        private static T ParseRequired<T>(IDictionary<string, object> options, string key, string errorMessage)
        {
            if (!options.ContainsKey(key) || options[key] == null)
            {
                throw new ArgumentException(errorMessage);
            }

            try
            {
                return (T)Convert.ChangeType(options[key], typeof(T));
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Invalid value for option '{key}': {ex.Message}");
            }
        }

        private static T ParseOptional<T>(IDictionary<string, object> options, string key, T defaultValue)
        {
            if (!options.ContainsKey(key) || options[key] == null)
            {
                return defaultValue;
            }

            try
            {
                // Handle string to numeric conversions
                if (typeof(T) == typeof(decimal) && options[key] is string stringValue)
                {
                    if (decimal.TryParse(stringValue, out decimal decimalResult))
                    {
                        return (T)(object)decimalResult;
                    }
                }

                if (typeof(T) == typeof(int) && options[key] is string intStringValue)
                {
                    if (int.TryParse(intStringValue, out int intResult))
                    {
                        return (T)(object)intResult;
                    }
                }

                return (T)Convert.ChangeType(options[key], typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }

        #endregion
    }
}
