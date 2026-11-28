using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TracePass.Application.Passports;
using TracePass.Infrastructure.Data;

namespace TracePass.Infrastructure.Services;

public class PassportCodeGenerator : IPassportCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int RandomLength = 6;
    private readonly ApplicationDbContext _dbContext;

    public PassportCodeGenerator(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> GenerateUniqueCodeAsync(CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var code = GenerateCandidate();
            var exists = await _dbContext.Products
                .AsNoTracking()
                .AnyAsync(p => p.PassportCode == code, cancellationToken);

            if (!exists)
            {
                return code;
            }
        }

        throw new InvalidOperationException("Failed to generate a unique passport code.");
    }

    public static string GenerateCandidate()
    {
        Span<char> buffer = stackalloc char[RandomLength];
        for (var i = 0; i < RandomLength; i++)
        {
            buffer[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
        }

        return $"TP-{new string(buffer)}";
    }
}
