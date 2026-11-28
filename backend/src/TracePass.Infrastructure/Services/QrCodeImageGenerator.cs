using QRCoder;
using TracePass.Application.Passports;

namespace TracePass.Infrastructure.Services;

public class QrCodeImageGenerator : IQrCodeImageGenerator
{
    public byte[] GeneratePng(string payloadUrl, int pixelsPerModule = 12)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(payloadUrl, QRCodeGenerator.ECCLevel.M);
        var pngQrCode = new PngByteQRCode(data);
        return pngQrCode.GetGraphic(pixelsPerModule);
    }
}
