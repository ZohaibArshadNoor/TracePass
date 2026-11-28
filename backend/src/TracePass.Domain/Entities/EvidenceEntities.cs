namespace TracePass.Domain.Entities;

public enum CertType
{
    OekoTex100 = 1,
    GOTS = 2,
    GRS = 3,
    BetterCotton = 4,
    Amfori = 5,
    Wrap = 6,
    Iso9001 = 7,
    Iso14001 = 8,
    TestReport = 9,
    ReachDeclaration = 10,
    Other = 11
}

public enum VerificationStatus
{
    Pending = 1,
    Verified = 2,
    Rejected = 3
}

public class StoredFile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string OriginalName { get; set; } = string.Empty;

    public string StoredName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string UploadedBy { get; set; } = string.Empty;

    public string Sha256 { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Certificate
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid OrganizationId { get; set; }

    public Organization? Organization { get; set; }

    public Guid? ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? BatchId { get; set; }

    public ProductBatch? Batch { get; set; }

    public Guid? MaterialId { get; set; }

    public Material? Material { get; set; }

    public CertType CertType { get; set; }

    public string CertificateNo { get; set; } = string.Empty;

    public string Issuer { get; set; } = string.Empty;

    public DateTimeOffset IssueDate { get; set; }

    public DateTimeOffset ExpiryDate { get; set; }

    public Guid? FileId { get; set; }

    public StoredFile? File { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;

    public string? VerificationNotes { get; set; }

    public string? VerifiedByUserId { get; set; }

    public DateTimeOffset? VerifiedAt { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class SupportingDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? OrganizationId { get; set; }

    public Organization? Organization { get; set; }

    public Guid? ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? BatchId { get; set; }

    public ProductBatch? Batch { get; set; }

    public Guid FileId { get; set; }

    public StoredFile? File { get; set; }

    public string Description { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
