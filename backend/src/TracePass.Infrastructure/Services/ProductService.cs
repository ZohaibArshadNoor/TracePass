using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TracePass.Application.AuditLogs;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Common.Paging;
using TracePass.Application.Passports;
using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Domain.Rules;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IPassportCodeGenerator _codeGenerator;
    private readonly IQrCodeImageGenerator _qrImageGenerator;
    private readonly string _publicBaseUrl;

    public ProductService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        IAuditLogService auditLogService,
        IPassportCodeGenerator codeGenerator,
        IQrCodeImageGenerator qrImageGenerator,
        IConfiguration configuration)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _codeGenerator = codeGenerator;
        _qrImageGenerator = qrImageGenerator;
        _publicBaseUrl = (configuration["PublicPortal:BaseUrl"] ?? "http://localhost:5173").TrimEnd('/');
    }

    public async Task<PagedResult<ProductSummaryDto>> GetPagedAsync(
        PagedRequest request,
        PassportStatus? status = null,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleProductsQueryAsync(cancellationToken);

        if (status.HasValue)
        {
            query = query.Where(p => p.PassportStatus == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim().ToLower();
            query = query.Where(p => p.Category.ToLower() == cat);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(search) ||
                p.PassportCode.ToLower().Contains(search) ||
                p.StyleNumber.ToLower().Contains(search) ||
                p.Brand.ToLower().Contains(search));
        }

        var isDescending = request.SortDescending.GetValueOrDefault(true);
        query = request.SortBy?.ToLower() switch
        {
            "name" => isDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "passportcode" => isDescending ? query.OrderByDescending(p => p.PassportCode) : query.OrderBy(p => p.PassportCode),
            "status" => isDescending ? query.OrderByDescending(p => p.PassportStatus) : query.OrderBy(p => p.PassportStatus),
            _ => isDescending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);

        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var items = await query
            .Select(p => new ProductSummaryDto
            {
                Id = p.Id,
                PassportCode = p.PassportCode,
                StyleNumber = p.StyleNumber,
                Name = p.Name,
                Category = p.Category,
                Brand = p.Brand,
                ManufacturerOrgId = p.ManufacturerOrgId,
                ManufacturerOrgName = p.ManufacturerOrg != null ? p.ManufacturerOrg.Name : string.Empty,
                PassportStatus = p.PassportStatus,
                ComplianceStatus = p.ComplianceStatus,
                PublishedAt = p.PublishedAt,
                CreatedAt = p.CreatedAt,
                UpdatedAt = p.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<ProductSummaryDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleProductsQueryAsync(cancellationToken);
        var product = await query
            .Include(p => p.ManufacturerOrg)
            .Include(p => p.Batches)
            .Include(p => p.Materials).ThenInclude(m => m.Material)
            .Include(p => p.Materials).ThenInclude(m => m.SupplierOrg)
            .Include(p => p.Claims)
            .Include(p => p.SustainabilityInfo)
            .Include(p => p.QrCode)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return product is null ? null : MapToDetailDto(product);
    }

    public async Task<ProductDetailDto> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var manufacturerOrgId = await ResolveManufacturerOrgIdForCreateAsync(request.ManufacturerOrgId, cancellationToken);
        var passportCode = await _codeGenerator.GenerateUniqueCodeAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;

        var product = new Product
        {
            PassportCode = passportCode,
            StyleNumber = request.StyleNumber.Trim(),
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Brand = request.Brand.Trim(),
            Description = request.Description?.Trim(),
            ManufacturerOrgId = manufacturerOrgId,
            PassportStatus = PassportStatus.Draft,
            ComplianceStatus = ComplianceStatus.NotEvaluated,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Products.Add(product);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductCreated",
            nameof(Product),
            product.Id.ToString(),
            null,
            new { product.PassportCode, product.StyleNumber, product.Name, product.Category, product.Brand, product.ManufacturerOrgId });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(product.Id, cancellationToken))!;
    }

    public async Task<ProductDetailDto?> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        EnsureEditable(product);

        var oldSnapshot = new { product.StyleNumber, product.Name, product.Category, product.Brand, product.Description };

        product.StyleNumber = request.StyleNumber.Trim();
        product.Name = request.Name.Trim();
        product.Category = request.Category.Trim();
        product.Brand = request.Brand.Trim();
        product.Description = request.Description?.Trim();
        product.UpdatedAt = DateTimeOffset.UtcNow;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductUpdated",
            nameof(Product),
            product.Id.ToString(),
            oldSnapshot,
            new { product.StyleNumber, product.Name, product.Category, product.Brand, product.Description });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDetailDto?> UpdateCompositionAsync(
        Guid id,
        UpdateCompositionRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(id, cancellationToken, includeMaterials: true);
        if (product is null)
        {
            return null;
        }

        EnsureEditable(product);

        var materialIds = request.Items.Select(i => i.MaterialId).Distinct().ToList();
        var supplierIds = request.Items.Select(i => i.SupplierOrgId).Distinct().ToList();

        var materialsById = await _dbContext.Materials
            .AsNoTracking()
            .Where(m => materialIds.Contains(m.Id) && m.IsActive)
            .ToDictionaryAsync(m => m.Id, cancellationToken);

        if (materialsById.Count != materialIds.Count)
        {
            throw new DomainRuleException("MATERIAL_NOT_FOUND", "One or more selected materials do not exist or are inactive.");
        }

        var suppliersById = await _dbContext.Organizations
            .AsNoTracking()
            .Where(o => supplierIds.Contains(o.Id) && o.IsActive && o.Type == OrganizationType.Supplier)
            .ToDictionaryAsync(o => o.Id, cancellationToken);

        if (suppliersById.Count != supplierIds.Count)
        {
            throw new DomainRuleException("SUPPLIER_NOT_FOUND", "One or more selected supplier organizations are invalid or inactive.");
        }

        var ruleInput = request.Items
            .Select(i => (materialsById[i.MaterialId].Category, i.Percentage))
            .ToList();
        CompositionRules.ValidateComposition(ruleInput);

        var oldItems = product.Materials
            .Select(m => new { m.MaterialId, m.SupplierOrgId, m.Percentage })
            .ToList();

        _dbContext.ProductMaterials.RemoveRange(product.Materials);

        var now = DateTimeOffset.UtcNow;
        var newEntities = request.Items.Select(i => new ProductMaterial
        {
            ProductId = product.Id,
            MaterialId = i.MaterialId,
            SupplierOrgId = i.SupplierOrgId,
            Percentage = i.Percentage,
            Notes = i.Notes?.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        _dbContext.ProductMaterials.AddRange(newEntities);
        product.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductCompositionUpdated",
            nameof(Product),
            product.Id.ToString(),
            oldItems,
            newEntities.Select(m => new { m.MaterialId, m.SupplierOrgId, m.Percentage }).ToList());

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDetailDto?> UpdateClaimsAsync(
        Guid id,
        UpdateClaimsRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(id, cancellationToken, includeClaims: true);
        if (product is null)
        {
            return null;
        }

        EnsureEditable(product);

        var oldClaims = product.Claims.Select(c => new { c.ClaimType, c.Description }).ToList();
        _dbContext.ProductClaims.RemoveRange(product.Claims);

        var now = DateTimeOffset.UtcNow;
        var newClaims = request.Claims.Select(c => new ProductClaim
        {
            ProductId = product.Id,
            ClaimType = c.ClaimType,
            Description = c.Description.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        }).ToList();

        _dbContext.ProductClaims.AddRange(newClaims);
        product.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductClaimsUpdated",
            nameof(Product),
            product.Id.ToString(),
            oldClaims,
            newClaims.Select(c => new { c.ClaimType, c.Description }).ToList());

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDetailDto?> UpdateSustainabilityAsync(
        Guid id,
        UpdateSustainabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(id, cancellationToken, includeSustainability: true);
        if (product is null)
        {
            return null;
        }

        EnsureEditable(product);

        var now = DateTimeOffset.UtcNow;
        var oldInfo = product.SustainabilityInfo is null
            ? null
            : new
            {
                product.SustainabilityInfo.RecycledContentPercent,
                product.SustainabilityInfo.CarbonKgPerUnit,
                product.SustainabilityInfo.RecyclabilityNotes
            };

        if (product.SustainabilityInfo is null)
        {
            product.SustainabilityInfo = new SustainabilityInfo
            {
                ProductId = product.Id,
                RecycledContentPercent = request.RecycledContentPercent,
                CarbonKgPerUnit = request.CarbonKgPerUnit,
                RecyclabilityNotes = request.RecyclabilityNotes?.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.SustainabilityInfos.Add(product.SustainabilityInfo);
        }
        else
        {
            product.SustainabilityInfo.RecycledContentPercent = request.RecycledContentPercent;
            product.SustainabilityInfo.CarbonKgPerUnit = request.CarbonKgPerUnit;
            product.SustainabilityInfo.RecyclabilityNotes = request.RecyclabilityNotes?.Trim();
            product.SustainabilityInfo.UpdatedAt = now;
        }

        product.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductSustainabilityUpdated",
            nameof(Product),
            product.Id.ToString(),
            oldInfo,
            new
            {
                product.SustainabilityInfo.RecycledContentPercent,
                product.SustainabilityInfo.CarbonKgPerUnit,
                product.SustainabilityInfo.RecyclabilityNotes
            });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductBatchDto?> AddBatchAsync(
        Guid productId,
        CreateBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        EnsureEditable(product);

        var now = DateTimeOffset.UtcNow;
        var batch = new ProductBatch
        {
            ProductId = product.Id,
            BatchNo = request.BatchNo.Trim(),
            ProductionOrderNo = request.ProductionOrderNo?.Trim(),
            ManufactureDate = request.ManufactureDate.ToUniversalTime(),
            ProductionLocation = request.ProductionLocation.Trim(),
            Quantity = request.Quantity,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.ProductBatches.Add(batch);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "BatchCreated",
            nameof(ProductBatch),
            batch.Id.ToString(),
            null,
            new { batch.ProductId, batch.BatchNo, batch.ProductionLocation, batch.Quantity });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapBatchDto(batch);
    }

    public async Task<ProductBatchDto?> UpdateBatchAsync(
        Guid productId,
        Guid batchId,
        UpdateBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return null;
        }

        EnsureEditable(product);

        var batch = await _dbContext.ProductBatches
            .FirstOrDefaultAsync(b => b.Id == batchId && b.ProductId == productId, cancellationToken);
        if (batch is null)
        {
            return null;
        }

        var oldSnapshot = new { batch.BatchNo, batch.ProductionOrderNo, batch.ManufactureDate, batch.ProductionLocation, batch.Quantity };

        batch.BatchNo = request.BatchNo.Trim();
        batch.ProductionOrderNo = request.ProductionOrderNo?.Trim();
        batch.ManufactureDate = request.ManufactureDate.ToUniversalTime();
        batch.ProductionLocation = request.ProductionLocation.Trim();
        batch.Quantity = request.Quantity;
        batch.UpdatedAt = DateTimeOffset.UtcNow;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "BatchUpdated",
            nameof(ProductBatch),
            batch.Id.ToString(),
            oldSnapshot,
            new { batch.BatchNo, batch.ProductionOrderNo, batch.ManufactureDate, batch.ProductionLocation, batch.Quantity });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapBatchDto(batch);
    }

    public async Task<bool> DeleteBatchAsync(
        Guid productId,
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(productId, cancellationToken);
        if (product is null)
        {
            return false;
        }

        EnsureEditable(product);

        var batch = await _dbContext.ProductBatches
            .FirstOrDefaultAsync(b => b.Id == batchId && b.ProductId == productId, cancellationToken);
        if (batch is null)
        {
            return false;
        }

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "BatchDeleted",
            nameof(ProductBatch),
            batch.Id.ToString(),
            new { batch.BatchNo, batch.Quantity },
            null);

        _dbContext.ProductBatches.Remove(batch);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<ProductDetailDto?> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var oldStatus = product.PassportStatus;
        PassportStateMachine.EnsureValidTransition(oldStatus, PassportStatus.Submitted);

        product.PassportStatus = PassportStatus.Submitted;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductSubmitted",
            nameof(Product),
            product.Id.ToString(),
            new { PassportStatus = oldStatus.ToString() },
            new { PassportStatus = product.PassportStatus.ToString() });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<ProductDetailDto?> PublishAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await GetMutableProductAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        var oldStatus = product.PassportStatus;
        PassportStateMachine.EnsureCanPublish(oldStatus, product.ComplianceStatus);

        var now = DateTimeOffset.UtcNow;
        product.PassportStatus = PassportStatus.Published;
        product.PublishedAt = now;
        product.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "ProductPublished",
            nameof(Product),
            product.Id.ToString(),
            new { PassportStatus = oldStatus.ToString() },
            new { PassportStatus = product.PassportStatus.ToString(), product.PublishedAt });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(product.Id, cancellationToken);
    }

    public async Task<(QrCodeDto Metadata, byte[] PngBytes)?> GetOrGenerateQrAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var accessibleQuery = await BuildAccessibleProductsQueryAsync(cancellationToken);
        var product = await accessibleQuery
            .Include(p => p.QrCode)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return null;
        }

        var targetUrl = $"{_publicBaseUrl}/p/{product.PassportCode}";
        var now = DateTimeOffset.UtcNow;

        if (product.QrCode is null)
        {
            var qr = new QrCode
            {
                ProductId = product.Id,
                CodeValue = targetUrl,
                GeneratedAt = now,
                CreatedAt = now,
                UpdatedAt = now
            };
            _dbContext.QrCodes.Add(qr);
            product.QrCode = qr;

            _auditLogService.StageEntry(
                _currentUser.UserId,
                AuditSource.User,
                "QrCodeGenerated",
                nameof(QrCode),
                qr.Id.ToString(),
                null,
                new { qr.ProductId, qr.CodeValue });

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var pngBytes = _qrImageGenerator.GeneratePng(product.QrCode.CodeValue);
        var metadata = new QrCodeDto
        {
            Id = product.QrCode.Id,
            CodeValue = product.QrCode.CodeValue,
            GeneratedAt = product.QrCode.GeneratedAt
        };

        return (metadata, pngBytes);
    }

    private async Task<IQueryable<Product>> BuildAccessibleProductsQueryAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.Products.AsNoTracking().AsQueryable();

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return query;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);

        if (_currentUser.IsInRole(TracePassRoles.Manufacturer))
        {
            return orgId.HasValue
                ? query.Where(p => p.ManufacturerOrgId == orgId.Value)
                : query.Where(_ => false);
        }

        if (_currentUser.IsInRole(TracePassRoles.Supplier))
        {
            return orgId.HasValue
                ? query.Where(p => p.Materials.Any(m => m.SupplierOrgId == orgId.Value))
                : query.Where(_ => false);
        }

        // Distributors and Buyers can inspect published passports.
        return query.Where(p => p.PassportStatus == PassportStatus.Published);
    }

    private async Task<Product?> GetMutableProductAsync(
        Guid id,
        CancellationToken cancellationToken,
        bool includeMaterials = false,
        bool includeClaims = false,
        bool includeSustainability = false)
    {
        IQueryable<Product> query = _dbContext.Products;
        if (includeMaterials)
        {
            query = query.Include(p => p.Materials);
        }

        if (includeClaims)
        {
            query = query.Include(p => p.Claims);
        }

        if (includeSustainability)
        {
            query = query.Include(p => p.SustainabilityInfo);
        }

        var product = await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        if (_currentUser.IsAdministrator)
        {
            return product;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue || product.ManufacturerOrgId != orgId.Value)
        {
            throw new UnauthorizedAccessException("You do not have permission to modify this product passport.");
        }

        return product;
    }

    private async Task<Guid> ResolveManufacturerOrgIdForCreateAsync(
        Guid? requestedOrgId,
        CancellationToken cancellationToken)
    {
        if (_currentUser.IsAdministrator)
        {
            if (!requestedOrgId.HasValue)
            {
                throw new DomainRuleException(
                    "MANUFACTURER_ORG_REQUIRED",
                    "Administrator must specify ManufacturerOrgId when creating a product passport.");
            }

            var exists = await _dbContext.Organizations
                .AsNoTracking()
                .AnyAsync(o => o.Id == requestedOrgId.Value && o.IsActive && o.Type == OrganizationType.Manufacturer, cancellationToken);

            if (!exists)
            {
                throw new DomainRuleException(
                    "MANUFACTURER_ORG_INVALID",
                    "Specified organization is not an active Manufacturer.");
            }

            return requestedOrgId.Value;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            throw new DomainRuleException(
                "ORGANIZATION_NOT_ASSIGNED",
                "Current user is not assigned to an active organization.");
        }

        return orgId.Value;
    }

    private static void EnsureEditable(Product product)
    {
        if (!PassportStateMachine.CanEditPassportDetails(product.PassportStatus))
        {
            throw new DomainRuleException(
                "PASSPORT_LOCKED",
                $"Product passport cannot be modified while in '{product.PassportStatus}' status.");
        }
    }

    private static ProductBatchDto MapBatchDto(ProductBatch batch) => new()
    {
        Id = batch.Id,
        ProductId = batch.ProductId,
        BatchNo = batch.BatchNo,
        ProductionOrderNo = batch.ProductionOrderNo,
        ManufactureDate = batch.ManufactureDate,
        ProductionLocation = batch.ProductionLocation,
        Quantity = batch.Quantity,
        CreatedAt = batch.CreatedAt
    };

    private static ProductDetailDto MapToDetailDto(Product product) => new()
    {
        Id = product.Id,
        PassportCode = product.PassportCode,
        StyleNumber = product.StyleNumber,
        Name = product.Name,
        Category = product.Category,
        Brand = product.Brand,
        ManufacturerOrgId = product.ManufacturerOrgId,
        ManufacturerOrgName = product.ManufacturerOrg?.Name ?? string.Empty,
        Description = product.Description,
        PassportStatus = product.PassportStatus,
        ComplianceStatus = product.ComplianceStatus,
        PublishedAt = product.PublishedAt,
        CreatedAt = product.CreatedAt,
        UpdatedAt = product.UpdatedAt,
        Batches = product.Batches
            .OrderByDescending(b => b.ManufactureDate)
            .Select(MapBatchDto)
            .ToList(),
        Materials = product.Materials
            .OrderByDescending(m => m.Percentage)
            .Select(m => new ProductMaterialDto
            {
                Id = m.Id,
                MaterialId = m.MaterialId,
                MaterialName = m.Material?.Name ?? string.Empty,
                MaterialCategory = m.Material?.Category ?? MaterialCategory.Fibre,
                OriginCountry = m.Material?.OriginCountry ?? string.Empty,
                SupplierOrgId = m.SupplierOrgId,
                SupplierOrgName = m.SupplierOrg?.Name ?? string.Empty,
                Percentage = m.Percentage,
                Notes = m.Notes
            })
            .ToList(),
        Claims = product.Claims
            .OrderBy(c => c.ClaimType)
            .Select(c => new ProductClaimDto
            {
                Id = c.Id,
                ClaimType = c.ClaimType,
                Description = c.Description,
                CreatedAt = c.CreatedAt
            })
            .ToList(),
        SustainabilityInfo = product.SustainabilityInfo is null
            ? null
            : new SustainabilityInfoDto
            {
                Id = product.SustainabilityInfo.Id,
                RecycledContentPercent = product.SustainabilityInfo.RecycledContentPercent,
                CarbonKgPerUnit = product.SustainabilityInfo.CarbonKgPerUnit,
                RecyclabilityNotes = product.SustainabilityInfo.RecyclabilityNotes,
                UpdatedAt = product.SustainabilityInfo.UpdatedAt
            },
        QrCode = product.QrCode is null
            ? null
            : new QrCodeDto
            {
                Id = product.QrCode.Id,
                CodeValue = product.QrCode.CodeValue,
                GeneratedAt = product.QrCode.GeneratedAt
            }
    };
}
