using TracePass.Domain.Entities;

namespace TracePass.Application.Certificates;

public class StoredFileDto
{
    public Guid Id { get; set; }
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class CertificateDto
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string? PassportCode { get; set; }
    public Guid? BatchId { get; set; }
    public string? BatchNo { get; set; }
    public Guid? MaterialId { get; set; }
    public string? MaterialName { get; set; }
    public CertType CertType { get; set; }
    public string CertificateNo { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public DateTimeOffset IssueDate { get; set; }
    public DateTimeOffset ExpiryDate { get; set; }
    public bool IsExpired { get; set; }
    public bool IsExpiringSoon { get; set; }
    public int DaysUntilExpiry { get; set; }
    public Guid? FileId { get; set; }
    public StoredFileDto? File { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string? VerificationNotes { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class CreateCertificateRequest
{
    public Guid? OrganizationId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? MaterialId { get; set; }
    public CertType CertType { get; set; }
    public string CertificateNo { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public DateTimeOffset IssueDate { get; set; }
    public DateTimeOffset ExpiryDate { get; set; }
    public Guid? FileId { get; set; }
}

public class VerifyCertificateRequest
{
    public string? Notes { get; set; }
}

public class SupportingDocumentDto
{
    public Guid Id { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? BatchId { get; set; }
    public Guid FileId { get; set; }
    public StoredFileDto File { get; set; } = new();
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public class FileUploadPayload
{
    public string FileName { get; set; } = string.Empty;
    public string? ContentType { get; set; }
    public long SizeBytes { get; set; }
    public Stream Content { get; set; } = Stream.Null;
}

public class FileDownloadResult
{
    public Stream Stream { get; set; } = Stream.Null;
    public string ContentType { get; set; } = "application/octet-stream";
    public string FileName { get; set; } = string.Empty;
}
