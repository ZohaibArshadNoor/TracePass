using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TracePass.Application.Operations;
using TracePass.Application.Passports;
using TracePass.Infrastructure.Data;

namespace TracePass.Infrastructure.Services;

public class PdfReportService : IPdfReportService
{
    private readonly IProductService _productService;
    private readonly ApplicationDbContext _dbContext;

    static PdfReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public PdfReportService(IProductService productService, ApplicationDbContext dbContext)
    {
        _productService = productService;
        _dbContext = dbContext;
    }

    public async Task<byte[]?> GeneratePassportPdfAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await _productService.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var qrResult = await _productService.GetOrGenerateQrAsync(productId, cancellationToken);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken4));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text("TracePass Digital Product Passport").FontSize(18).Bold().FontColor("#0F2922");
                        col.Item().Text($"{product.Name} ({product.PassportCode})").FontSize(12).SemiBold().FontColor("#059669");
                    });

                    if (qrResult.HasValue)
                    {
                        row.ConstantItem(72).Height(72).Image(qrResult.Value.PngBytes);
                    }
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(info =>
                    {
                        info.Spacing(4);
                        info.Item().Text("Product Identity").Bold().FontSize(12);
                        info.Item().Text($"Style Number: {product.StyleNumber}   |   Brand: {product.Brand}   |   Category: {product.Category}");
                        info.Item().Text($"Manufacturer: {product.ManufacturerOrgName}");
                        info.Item().Text($"Passport Status: {product.PassportStatus}   |   Compliance: {product.ComplianceStatus}");
                        if (!string.IsNullOrWhiteSpace(product.Description))
                        {
                            info.Item().Text(product.Description);
                        }
                    });

                    col.Item().Text("Material Composition").Bold().FontSize(12);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background("#0F2922").Padding(5).Text("Material").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(5).Text("Category").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(5).Text("Origin").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(5).Text("Supplier").FontColor(Colors.White).Bold();
                            header.Cell().Background("#0F2922").Padding(5).Text("%").FontColor(Colors.White).Bold();
                        });

                        foreach (var mat in product.Materials)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(mat.MaterialName);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(mat.MaterialCategory.ToString());
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(mat.OriginCountry);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(mat.SupplierOrgName);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text($"{mat.Percentage:0.##}%");
                        }
                    });

                    if (product.Claims.Count > 0)
                    {
                        col.Item().Text("Sustainability & Compliance Claims").Bold().FontSize(12);
                        foreach (var claim in product.Claims)
                        {
                            col.Item().Text($"• {claim.ClaimType}: {claim.Description}");
                        }
                    }

                    if (product.Batches.Count > 0)
                    {
                        col.Item().Text("Production Batches").Bold().FontSize(12);
                        foreach (var batch in product.Batches)
                        {
                            col.Item().Text($"• Batch {batch.BatchNo} — {batch.Quantity:N0} units — {batch.ProductionLocation} ({batch.ManufactureDate:yyyy-MM-dd})");
                        }
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"Generated by TracePass on {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC   |   Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }

    public async Task<byte[]?> GenerateComplianceReportPdfAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await _productService.GetByIdAsync(productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var latestRun = await _dbContext.ComplianceCheckRuns
            .AsNoTracking()
            .Include(r => r.Checks)
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        var reviews = await _dbContext.ComplianceReviews
            .AsNoTracking()
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.ReviewedAt)
            .ToListAsync(cancellationToken);

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text("TracePass Compliance & Audit Report").FontSize(18).Bold().FontColor("#0F2922");
                    col.Item().Text($"{product.Name} ({product.PassportCode}) — Overall Status: {product.ComplianceStatus}").FontSize(11).SemiBold();
                });

                page.Content().PaddingVertical(16).Column(col =>
                {
                    col.Spacing(10);

                    if (latestRun is null)
                    {
                        col.Item().Text("No compliance check runs have been executed for this product yet.");
                    }
                    else
                    {
                        col.Item().Text($"Latest Check Run: {latestRun.StartedAt:yyyy-MM-dd HH:mm} UTC   |   Result: {latestRun.OverallResult}").SemiBold();
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(1);
                                columns.RelativeColumn(4);
                            });

                            table.Header(h =>
                            {
                                h.Cell().Background("#0F2922").Padding(5).Text("Rule").FontColor(Colors.White).Bold();
                                h.Cell().Background("#0F2922").Padding(5).Text("Severity").FontColor(Colors.White).Bold();
                                h.Cell().Background("#0F2922").Padding(5).Text("Result").FontColor(Colors.White).Bold();
                                h.Cell().Background("#0F2922").Padding(5).Text("Details").FontColor(Colors.White).Bold();
                            });

                            foreach (var check in latestRun.Checks.OrderBy(c => c.RuleName))
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(check.RuleName);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(check.Severity.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(check.Result.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(5).Text(check.Details);
                            }
                        });
                    }

                    if (reviews.Count > 0)
                    {
                        col.Item().PaddingTop(8).Text("Auditor Review History").Bold().FontSize(12);
                        foreach (var review in reviews)
                        {
                            col.Item().Text($"• [{review.ReviewedAt:yyyy-MM-dd HH:mm} UTC] {review.Decision}: {review.Comments}");
                        }
                    }
                });

                page.Footer().AlignCenter().Text($"TracePass Compliance Report — {DateTimeOffset.UtcNow:yyyy-MM-dd HH:mm} UTC");
            });
        });

        return document.GeneratePdf();
    }
}
