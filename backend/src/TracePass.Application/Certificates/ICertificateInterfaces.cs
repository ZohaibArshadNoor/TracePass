using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Application.Certificates;

public interface IFileStorage
{
    Task<string> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(
        string storedName,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string storedName,
        CancellationToken cancellationToken = default);
}

public interface ICertificateService
{
    Task<PagedResult<CertificateDto>> GetPagedAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? organizationId = null,
        CertType? certType = null,
        VerificationStatus? verificationStatus = null,
        bool? expiringSoonOnly = null,
        CancellationToken cancellationToken = default);

    Task<CertificateDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CertificateDto> CreateAsync(
        CreateCertificateRequest request,
        FileUploadPayload? file = null,
        CancellationToken cancellationToken = default);

    Task<CertificateDto?> VerifyAsync(
        Guid id,
        bool approved,
        string? notes,
        CancellationToken cancellationToken = default);

    Task<FileDownloadResult?> DownloadCertificateFileAsync(
        Guid certificateId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<SupportingDocumentDto>> GetDocumentsAsync(
        PagedRequest request,
        Guid? productId = null,
        Guid? organizationId = null,
        CancellationToken cancellationToken = default);

    Task<SupportingDocumentDto> UploadDocumentAsync(
        Guid? organizationId,
        Guid? productId,
        Guid? batchId,
        string description,
        FileUploadPayload file,
        CancellationToken cancellationToken = default);

    Task<FileDownloadResult?> DownloadDocumentFileAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
}
