using TracePass.Domain.Exceptions;

namespace TracePass.Domain.Rules;

public static class FileValidationRules
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly IReadOnlyDictionary<string, string> AllowedContentTypesByExtension =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

    public static string ValidateAndDetectContentType(
        string fileName,
        string? declaredContentType,
        long sizeBytes,
        ReadOnlySpan<byte> headerBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new DomainRuleException("FILE_NAME_REQUIRED", "File name is required.");
        }

        if (sizeBytes <= 0)
        {
            throw new DomainRuleException("FILE_EMPTY", "Uploaded file cannot be empty.");
        }

        if (sizeBytes > MaxFileSizeBytes)
        {
            throw new DomainRuleException(
                "FILE_TOO_LARGE",
                $"File exceeds the maximum allowed size of {MaxFileSizeBytes / (1024 * 1024)} MB.");
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedContentTypesByExtension.TryGetValue(extension, out var expectedContentType))
        {
            throw new DomainRuleException(
                "FILE_EXTENSION_NOT_ALLOWED",
                "Only PDF, JPG, and PNG files are allowed.");
        }

        var detectedType = DetectMagicBytesContentType(headerBytes);
        if (detectedType is null || !string.Equals(detectedType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainRuleException(
                "FILE_MAGIC_BYTES_MISMATCH",
                "File contents do not match the declared PDF, JPG, or PNG file format.");
        }

        if (!string.IsNullOrWhiteSpace(declaredContentType))
        {
            var normalizedDeclared = declaredContentType.Trim().ToLowerInvariant();
            var matchesDeclared = normalizedDeclared == expectedContentType ||
                                  (expectedContentType == "image/jpeg" && normalizedDeclared == "image/jpg");
            if (!matchesDeclared)
            {
                throw new DomainRuleException(
                    "FILE_CONTENT_TYPE_MISMATCH",
                    $"Declared content type '{declaredContentType}' does not match '{expectedContentType}'.");
            }
        }

        return expectedContentType;
    }

    public static string? DetectMagicBytesContentType(ReadOnlySpan<byte> headerBytes)
    {
        // PDF: %PDF-
        if (headerBytes.Length >= 5 &&
            headerBytes[0] == 0x25 &&
            headerBytes[1] == 0x50 &&
            headerBytes[2] == 0x44 &&
            headerBytes[3] == 0x46 &&
            headerBytes[4] == 0x2D)
        {
            return "application/pdf";
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (headerBytes.Length >= 8 &&
            headerBytes[0] == 0x89 &&
            headerBytes[1] == 0x50 &&
            headerBytes[2] == 0x4E &&
            headerBytes[3] == 0x47 &&
            headerBytes[4] == 0x0D &&
            headerBytes[5] == 0x0A &&
            headerBytes[6] == 0x1A &&
            headerBytes[7] == 0x0A)
        {
            return "image/png";
        }

        // JPEG: FF D8 FF
        if (headerBytes.Length >= 3 &&
            headerBytes[0] == 0xFF &&
            headerBytes[1] == 0xD8 &&
            headerBytes[2] == 0xFF)
        {
            return "image/jpeg";
        }

        return null;
    }
}

public static class CertificateExpiryRules
{
    public const int DefaultExpiringSoonDays = 30;

    public static bool IsExpired(DateTimeOffset expiryDate, DateTimeOffset utcNow) =>
        expiryDate <= utcNow;

    public static bool IsExpiringSoon(
        DateTimeOffset expiryDate,
        DateTimeOffset utcNow,
        int warnDays = DefaultExpiringSoonDays) =>
        expiryDate > utcNow && expiryDate <= utcNow.AddDays(warnDays);

    public static int DaysUntilExpiry(DateTimeOffset expiryDate, DateTimeOffset utcNow) =>
        (int)Math.Floor((expiryDate - utcNow).TotalDays);
}
