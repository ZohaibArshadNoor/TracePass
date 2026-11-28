using TracePass.Infrastructure.Services;

namespace TracePass.UnitTests.Passports;

public class PassportGeneratorsTests
{
    [Fact]
    public void GenerateCandidate_FollowsExpectedPrefixAndLength()
    {
        var code = PassportCodeGenerator.GenerateCandidate();

        Assert.StartsWith("TP-", code);
        Assert.Equal(9, code.Length);
        Assert.DoesNotContain('O', code[3..]);
        Assert.DoesNotContain('0', code[3..]);
        Assert.DoesNotContain('I', code[3..]);
        Assert.DoesNotContain('1', code[3..]);
    }

    [Fact]
    public void GeneratePng_ReturnsValidPngHeader()
    {
        var generator = new QrCodeImageGenerator();
        var bytes = generator.GeneratePng("https://tracepass.example/p/TP-BF4K9X");

        Assert.True(bytes.Length > 100);
        // PNG magic bytes: 89 50 4E 47 0D 0A 1A 0A
        Assert.Equal(0x89, bytes[0]);
        Assert.Equal(0x50, bytes[1]);
        Assert.Equal(0x4E, bytes[2]);
        Assert.Equal(0x47, bytes[3]);
    }
}
