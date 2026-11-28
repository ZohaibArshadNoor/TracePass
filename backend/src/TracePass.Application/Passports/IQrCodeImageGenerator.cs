namespace TracePass.Application.Passports;

public interface IQrCodeImageGenerator
{
    byte[] GeneratePng(string payloadUrl, int pixelsPerModule = 12);
}
