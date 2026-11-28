namespace TracePass.Application.Passports;

public interface IPassportCodeGenerator
{
    Task<string> GenerateUniqueCodeAsync(CancellationToken cancellationToken = default);
}
