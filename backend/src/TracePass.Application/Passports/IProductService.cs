using TracePass.Application.Common.Paging;
using TracePass.Domain.Entities;

namespace TracePass.Application.Passports;

public interface IProductService
{
    Task<PagedResult<ProductSummaryDto>> GetPagedAsync(
        PagedRequest request,
        PassportStatus? status = null,
        string? category = null,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> UpdateCompositionAsync(
        Guid id,
        UpdateCompositionRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> UpdateClaimsAsync(
        Guid id,
        UpdateClaimsRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> UpdateSustainabilityAsync(
        Guid id,
        UpdateSustainabilityRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductBatchDto?> AddBatchAsync(
        Guid productId,
        CreateBatchRequest request,
        CancellationToken cancellationToken = default);

    Task<ProductBatchDto?> UpdateBatchAsync(
        Guid productId,
        Guid batchId,
        UpdateBatchRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteBatchAsync(
        Guid productId,
        Guid batchId,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> SubmitAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<ProductDetailDto?> PublishAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<(QrCodeDto Metadata, byte[] PngBytes)?> GetOrGenerateQrAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
