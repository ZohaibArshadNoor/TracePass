using TracePass.Domain.Exceptions;
using TracePass.Domain.Rules;

namespace TracePass.UnitTests.Evidence;

public class FileValidationRulesTests
{
    [Fact]
    public void ValidateAndDetectContentType_AcceptsValidPdfMagicBytes()
    {
        byte[] pdfHeader = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34];

        var contentType = FileValidationRules.ValidateAndDetectContentType(
            "gots-cert.pdf",
            "application/pdf",
            1024,
            pdfHeader);

        Assert.Equal("application/pdf", contentType);
    }

    [Fact]
    public void ValidateAndDetectContentType_AcceptsValidPngAndJpeg()
    {
        byte[] pngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        byte[] jpgHeader = [0xFF, 0xD8, 0xFF, 0xE0];

        Assert.Equal("image/png", FileValidationRules.ValidateAndDetectContentType("scan.png", "image/png", 512, pngHeader));
        Assert.Equal("image/jpeg", FileValidationRules.ValidateAndDetectContentType("scan.jpg", "image/jpeg", 512, jpgHeader));
    }

    [Fact]
    public void ValidateAndDetectContentType_RejectsSpoofedExtensionOrExeMagicBytes()
    {
        byte[] exeHeader = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00]; // MZ

        var ex = Assert.Throws<DomainRuleException>(() =>
            FileValidationRules.ValidateAndDetectContentType("malicious.pdf", "application/pdf", 512, exeHeader));

        Assert.Equal("FILE_MAGIC_BYTES_MISMATCH", ex.Code);
    }

    [Fact]
    public void ValidateAndDetectContentType_RejectsOversizedFile()
    {
        byte[] pdfHeader = [0x25, 0x50, 0x44, 0x46, 0x2D];

        var ex = Assert.Throws<DomainRuleException>(() =>
            FileValidationRules.ValidateAndDetectContentType("huge.pdf", "application/pdf", FileValidationRules.MaxFileSizeBytes + 1, pdfHeader));

        Assert.Equal("FILE_TOO_LARGE", ex.Code);
    }

    [Fact]
    public void CertificateExpiryRules_ComputesExpiredAndExpiringSoon()
    {
        var now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.True(CertificateExpiryRules.IsExpired(now.AddDays(-1), now));
        Assert.False(CertificateExpiryRules.IsExpiringSoon(now.AddDays(-1), now));

        Assert.False(CertificateExpiryRules.IsExpired(now.AddDays(10), now));
        Assert.True(CertificateExpiryRules.IsExpiringSoon(now.AddDays(10), now));
        Assert.Equal(10, CertificateExpiryRules.DaysUntilExpiry(now.AddDays(10), now));

        Assert.False(CertificateExpiryRules.IsExpiringSoon(now.AddDays(60), now));
    }
}
