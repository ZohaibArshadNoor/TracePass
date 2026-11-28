using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TracePass.Application.AuditLogs;
using TracePass.Application.Certificates;
using TracePass.Application.Common.Interfaces;
using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;
using TracePass.Domain.Exceptions;
using TracePass.Domain.Rules;
using TracePass.Infrastructure.Data;
using TracePass.Infrastructure.Identity;

namespace TracePass.Infrastructure.Services;

public class CertificateService : ICertificateService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogService _auditLogService;
    private readonly IFileStorage _fileStorage;

    public CertificateService(
        ApplicationDbContext dbContext,
        ICurrentUser currentUser,
        IAuditLogService auditLogService,
        IFileStorage fileStorage)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _auditLogService = auditLogService;
        _fileStorage = fileStorage;
    }

    public async Task<PagedResult<CertificateDto>> GetPagedAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? organizationId = null,
        CertType? certType = null,
        VerificationStatus? verificationStatus = null,
        bool? expiringSoonOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleCertificatesQueryAsync(cancellationToken);

        if (productId.HasValue)
        {
            query = query.Where(c => c.ProductId == productId.Value);
        }

        if (organizationId.HasValue)
        {
            query = query.Where(c => c.OrganizationId == organizationId.Value);
        }

        if (certType.HasValue)
        {
            query = query.Where(c => c.CertType == certType.Value);
        }

        if (verificationStatus.HasValue)
        {
            query = query.Where(c => c.VerificationStatus == verificationStatus.Value);
        }

        var utcNow = DateTimeOffset.UtcNow;
        if (expiringSoonOnly == true)
        {
            var horizon = utcNow.AddDays(CertificateExpiryRules.DefaultExpiringSoonDays);
            query = query.Where(c => c.ExpiryDate > utcNow && c.ExpiryDate <= horizon);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(c =>
                c.CertificateNo.ToLower().Contains(search) ||
                c.Issuer.ToLower().Contains(search) ||
                (c.Organization != null && c.Organization.Name.ToLower().Contains(search)));
        }

        var isDescending = request.SortDescending.GetValueOrDefault(false);
        query = request.SortBy?.ToLower() switch
        {
            "createdat" => isDescending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            "certificateno" => isDescending ? query.OrderByDescending(c => c.CertificateNo) : query.OrderBy(c => c.CertificateNo),
            _ => isDescending ? query.OrderByDescending(c => c.ExpiryDate) : query.OrderBy(c => c.ExpiryDate)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var entities = await query
            .Include(c => c.Organization)
            .Include(c => c.Product)
            .Include(c => c.Batch)
            .Include(c => c.Material)
            .Include(c => c.File)
            .ToListAsync(cancellationToken);

        var items = entities.Select(c => MapCertificateDto(c, utcNow)).ToList();
        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<CertificateDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<CertificateDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleCertificatesQueryAsync(cancellationToken);
        var entity = await query
            .Include(c => c.Organization)
            .Include(c => c.Product)
            .Include(c => c.Batch)
            .Include(c => c.Material)
            .Include(c => c.File)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return entity is null ? null : MapCertificateDto(entity, DateTimeOffset.UtcNow);
    }

    public async Task<CertificateDto> CreateAsync(
        CreateCertificateRequest request,
        FileUploadPayload? file = null,
        CancellationToken cancellationToken = default)
    {
        var orgId = await ResolveOrganizationForUploadAsync(request.OrganizationId, cancellationToken);
        var normalizedNo = request.CertificateNo.Trim();
        var normalizedIssuer = request.Issuer.Trim();

        var duplicateExists = await _dbContext.Certificates
            .AsNoTracking()
            .AnyAsync(c =>
                c.CertificateNo.ToLower() == normalizedNo.ToLower() &&
                c.Issuer.ToLower() == normalizedIssuer.ToLower(),
                cancellationToken);

        if (duplicateExists)
        {
            throw new DomainRuleException(
                "DUPLICATE_CERTIFICATE",
                $"A certificate with number '{normalizedNo}' from issuer '{normalizedIssuer}' already exists.");
        }

        await ValidateScopeReferencesAsync(request.ProductId, request.BatchId, request.MaterialId, cancellationToken);

        Guid? fileId = request.FileId;
        if (file is not null)
        {
            var stored = await PersistValidatedFileAsync(file, cancellationToken);
            fileId = stored.Id;
        }
        else if (fileId.HasValue)
        {
            var fileExists = await _dbContext.StoredFiles.AnyAsync(f => f.Id == fileId.Value, cancellationToken);
            if (!fileExists)
            {
                throw new DomainRuleException("FILE_NOT_FOUND", "Referenced stored file does not exist.");
            }
        }

        var now = DateTimeOffset.UtcNow;
        var cert = new Certificate
        {
            OrganizationId = orgId,
            ProductId = request.ProductId,
            BatchId = request.BatchId,
            MaterialId = request.MaterialId,
            CertType = request.CertType,
            CertificateNo = normalizedNo,
            Issuer = normalizedIssuer,
            IssueDate = request.IssueDate.ToUniversalTime(),
            ExpiryDate = request.ExpiryDate.ToUniversalTime(),
            FileId = fileId,
            VerificationStatus = VerificationStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.Certificates.Add(cert);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "CertificateCreated",
            nameof(Certificate),
            cert.Id.ToString(),
            null,
            new { cert.OrganizationId, cert.ProductId, CertType = cert.CertType.ToString(), cert.CertificateNo, cert.Issuer, cert.ExpiryDate });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(cert.Id, cancellationToken))!;
    }

    public async Task<CertificateDto?> VerifyAsync(
        Guid id,
        bool approved,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        var cert = await _dbContext.Certificates.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (cert is null)
        {
            return null;
        }

        var oldStatus = cert.VerificationStatus;
        var now = DateTimeOffset.UtcNow;

        cert.VerificationStatus = approved ? VerificationStatus.Verified : VerificationStatus.Rejected;
        cert.VerificationNotes = notes?.Trim();
        cert.VerifiedByUserId = _currentUser.UserId;
        cert.VerifiedAt = now;
        cert.UpdatedAt = now;

        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            approved ? "CertificateVerified" : "CertificateRejected",
            nameof(Certificate),
            cert.Id.ToString(),
            new { VerificationStatus = oldStatus.ToString() },
            new { VerificationStatus = cert.VerificationStatus.ToString(), cert.VerificationNotes });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(cert.Id, cancellationToken);
    }

    public async Task<FileDownloadResult?> DownloadCertificateFileAsync(
        Guid certificateId,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleCertificatesQueryAsync(cancellationToken);
        var cert = await query
            .Include(c => c.File)
            .FirstOrDefaultAsync(c => c.Id == certificateId, cancellationToken);

        if (cert?.File is null)
        {
            return null;
        }

        var stream = await _fileStorage.OpenReadAsync(cert.File.StoredName, cancellationToken);
        if (stream is null)
        {
            return null;
        }

        return new FileDownloadResult
        {
            Stream = stream,
            ContentType = cert.File.ContentType,
            FileName = cert.File.OriginalName
        };
    }

    public async Task<PagedResult<SupportingDocumentDto>> GetDocumentsAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleDocumentsQueryAsync(cancellationToken);

        if (productId.HasValue)
        {
            query = query.Where(d => d.ProductId == productId.Value);
        }

        if (organizationId.HasValue)
        {
            query = query.Where(d => d.OrganizationId == organizationId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(d =>
                d.Description.ToLower().Contains(search) ||
                (d.File != null && d.File.OriginalName.ToLower().Contains(search)));
        }

        query = query.OrderByDescending(d => d.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        if (request.IsPagingRequested)
        {
            query = query
                .Skip((request.ActualPageNumber - 1) * request.ActualPageSize)
                .Take(request.ActualPageSize);
        }

        var entities = await query
            .Include(d => d.Organization)
            .Include(d => d.File)
            .ToListAsync(cancellationToken);

        var items = entities.Select(d => new SupportingDocumentDto
        {
            Id = d.Id,
            OrganizationId = d.OrganizationId,
            OrganizationName = d.Organization?.Name,
            ProductId = d.ProductId,
            BatchId = d.BatchId,
            FileId = d.FileId,
            File = MapStoredFileDto(d.File!),
            Description = d.Description,
            CreatedAt = d.CreatedAt
        }).ToList();

        var returnedPageSize = request.IsPagingRequested ? request.ActualPageSize : (totalCount == 0 ? 1 : totalCount);
        return PagedResult<SupportingDocumentDto>.Create(items, totalCount, request.ActualPageNumber, returnedPageSize);
    }

    public async Task<SupportingDocumentDto> UploadDocumentAsync(
        Guid? organizationId,
        Guid? productId,
        Guid? batchId,
        string description,
        FileUploadPayload file,
        CancellationToken cancellationToken = default)
    {
        var resolvedOrgId = await ResolveOrganizationForUploadAsync(organizationId, cancellationToken);
        await ValidateScopeReferencesAsync(productId, batchId, null, cancellationToken);

        var storedFile = await PersistValidatedFileAsync(file, cancellationToken);
        var now = DateTimeOffset.UtcNow;

        var doc = new SupportingDocument
        {
            OrganizationId = resolvedOrgId,
            ProductId = productId,
            BatchId = batchId,
            FileId = storedFile.Id,
            Description = string.IsNullOrWhiteSpace(description) ? storedFile.OriginalName : description.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.SupportingDocuments.Add(doc);
        _auditLogService.StageEntry(
            _currentUser.UserId,
            AuditSource.User,
            "SupportingDocumentUploaded",
            nameof(SupportingDocument),
            doc.Id.ToString(),
            null,
            new { doc.OrganizationId, doc.ProductId, doc.BatchId, storedFile.OriginalName, storedFile.Sha256 });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new SupportingDocumentDto
        {
            Id = doc.Id,
            OrganizationId = doc.OrganizationId,
            ProductId = doc.ProductId,
            BatchId = doc.BatchId,
            FileId = doc.FileId,
            File = MapStoredFileDto(storedFile),
            Description = doc.Description,
            CreatedAt = doc.CreatedAt
        };
    }

    public async Task<FileDownloadResult?> DownloadDocumentFileAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var query = await BuildAccessibleDocumentsQueryAsync(cancellationToken);
        var doc = await query
            .Include(d => d.File)
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (doc?.File is null)
        {
            return null;
        }

        var stream = await _fileStorage.OpenReadAsync(doc.File.StoredName, cancellationToken);
        if (stream is null)
        {
            return null;
        }

        return new FileDownloadResult
        {
            Stream = stream,
            ContentType = doc.File.ContentType,
            FileName = doc.File.OriginalName
        };
    }

    private async Task<StoredFile> PersistValidatedFileAsync(
        FileUploadPayload file,
        CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await file.Content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        var detectedContentType = FileValidationRules.ValidateAndDetectContentType(
            file.FileName,
            file.ContentType,
            bytes.LongLength,
            bytes.AsSpan(0, Math.Min(bytes.Length, 16)));

        var sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var extension = Path.GetExtension(file.FileName);

        buffer.Position = 0;
        var storedName = await _fileStorage.SaveAsync(buffer, extension, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var entity = new StoredFile
        {
            OriginalName = Path.GetFileName(file.FileName),
            StoredName = storedName,
            ContentType = detectedContentType,
            SizeBytes = bytes.LongLength,
            UploadedBy = _currentUser.UserId ?? "system",
            Sha256 = sha256,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.StoredFiles.Add(entity);
        return entity;
    }

    private async Task<Guid> ResolveOrganizationForUploadAsync(
        Guid? requestedOrgId,
        CancellationToken cancellationToken)
    {
        if (_currentUser.IsAdministrator)
        {
            if (!requestedOrgId.HasValue)
            {
                throw new DomainRuleException("ORGANIZATION_REQUIRED", "Administrator must specify OrganizationId.");
            }

            var orgExists = await _dbContext.Organizations
                .AsNoTracking()
                .AnyAsync(o => o.Id == requestedOrgId.Value && o.IsActive, cancellationToken);
            if (!orgExists)
            {
                throw new DomainRuleException("ORGANIZATION_NOT_FOUND", "Specified organization does not exist or is inactive.");
            }

            return requestedOrgId.Value;
        }

        var userOrgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!userOrgId.HasValue)
        {
            throw new DomainRuleException("ORGANIZATION_NOT_ASSIGNED", "Current user does not belong to an active organization.");
        }

        if (requestedOrgId.HasValue && requestedOrgId.Value != userOrgId.Value)
        {
            throw new UnauthorizedAccessException("You can only upload evidence for your own organization.");
        }

        return userOrgId.Value;
    }

    private async Task ValidateScopeReferencesAsync(
        Guid? productId,
        Guid? batchId,
        Guid? materialId,
        CancellationToken cancellationToken)
    {
        if (productId.HasValue)
        {
            var productExists = await _dbContext.Products
                .AsNoTracking()
                .AnyAsync(p => p.Id == productId.Value, cancellationToken);
            if (!productExists)
            {
                throw new DomainRuleException("PRODUCT_NOT_FOUND", $"Product '{productId}' was not found.");
            }
        }

        if (batchId.HasValue)
        {
            var batchExists = await _dbContext.ProductBatches
                .AsNoTracking()
                .AnyAsync(b => b.Id == batchId.Value && (!productId.HasValue || b.ProductId == productId.Value), cancellationToken);
            if (!batchExists)
            {
                throw new DomainRuleException("BATCH_NOT_FOUND", "Specified batch was not found for this product.");
            }
        }

        if (materialId.HasValue)
        {
            var materialExists = await _dbContext.Materials
                .AsNoTracking()
                .AnyAsync(m => m.Id == materialId.Value && m.IsActive, cancellationToken);
            if (!materialExists)
            {
                throw new DomainRuleException("MATERIAL_NOT_FOUND", "Specified material does not exist or is inactive.");
            }
        }
    }

    private async Task<IQueryable<Certificate>> BuildAccessibleCertificatesQueryAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.Certificates.AsNoTracking().AsQueryable();

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return query;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            return query.Where(_ => false);
        }

        if (_currentUser.IsInRole(TracePassRoles.Manufacturer))
        {
            return query.Where(c =>
                c.OrganizationId == orgId.Value ||
                (c.Product != null && c.Product.ManufacturerOrgId == orgId.Value) ||
                _dbContext.ProductMaterials.Any(pm =>
                    pm.Product != null &&
                    pm.Product.ManufacturerOrgId == orgId.Value &&
                    (pm.SupplierOrgId == c.OrganizationId || (c.MaterialId.HasValue && pm.MaterialId == c.MaterialId.Value))));
        }

        return query.Where(c => c.OrganizationId == orgId.Value);
    }

    private async Task<IQueryable<SupportingDocument>> BuildAccessibleDocumentsQueryAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.SupportingDocuments.AsNoTracking().AsQueryable();

        if (_currentUser.IsAdministrator || _currentUser.IsInRole(TracePassRoles.Auditor))
        {
            return query;
        }

        var orgId = await _currentUser.GetOrganizationIdAsync(cancellationToken);
        if (!orgId.HasValue)
        {
            return query.Where(_ => false);
        }

        return query.Where(d =>
            d.OrganizationId == orgId.Value ||
            (d.Product != null && d.Product.ManufacturerOrgId == orgId.Value));
    }

    private static CertificateDto MapCertificateDto(Certificate c, DateTimeOffset utcNow) => new()
    {
        Id = c.Id,
        OrganizationId = c.OrganizationId,
        OrganizationName = c.Organization?.Name ?? string.Empty,
        ProductId = c.ProductId,
        ProductName = c.Product?.Name,
        PassportCode = c.Product?.PassportCode,
        BatchId = c.BatchId,
        BatchNo = c.Batch?.BatchNo,
        MaterialId = c.MaterialId,
        MaterialName = c.Material?.Name,
        CertType = c.CertType,
        CertificateNo = c.CertificateNo,
        Issuer = c.Issuer,
        IssueDate = c.IssueDate,
        ExpiryDate = c.ExpiryDate,
        IsExpired = CertificateExpiryRules.IsExpired(c.ExpiryDate, utcNow),
        IsExpiringSoon = CertificateExpiryRules.IsExpiringSoon(c.ExpiryDate, utcNow),
        DaysUntilExpiry = CertificateExpiryRules.DaysUntilExpiry(c.ExpiryDate, utcNow),
        FileId = c.FileId,
        File = c.File is null ? null : MapStoredFileDto(c.File),
        VerificationStatus = c.VerificationStatus,
        VerificationNotes = c.VerificationNotes,
        VerifiedAt = c.VerifiedAt,
        CreatedAt = c.CreatedAt
    };

    private static StoredFileDto MapStoredFileDto(StoredFile f) => new()
    {
        Id = f.Id,
        OriginalName = f.OriginalName,
        ContentType = f.ContentType,
        SizeBytes = f.SizeBytes,
        Sha256 = f.Sha256,
        CreatedAt = f.CreatedAt
    };
}
