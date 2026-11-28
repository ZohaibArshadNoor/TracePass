using Microsoft.Extensions.Configuration;
using TracePass.Application.Certificates;

namespace TracePass.Infrastructure.Services;

public class LocalFileStorage : IFileStorage
{
    private readonly string _rootDirectory;

    public LocalFileStorage(IConfiguration configuration)
    {
        var configured = configuration["FileStorage:RootPath"];
        _rootDirectory = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, "tracepass-storage")
            : Path.GetFullPath(configured);

        Directory.CreateDirectory(_rootDirectory);
    }

    public async Task<string> SaveAsync(
        Stream content,
        string extension,
        CancellationToken cancellationToken = default)
    {
        var safeExt = extension.StartsWith('.') ? extension.ToLowerInvariant() : $".{extension.ToLowerInvariant()}";
        var storedName = $"{Guid.NewGuid():N}{safeExt}";
        var fullPath = ResolveSafePath(storedName);

        await using var fileStream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await content.CopyToAsync(fileStream, cancellationToken);
        return storedName;
    }

    public Task<Stream?> OpenReadAsync(
        string storedName,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storedName);
        if (!File.Exists(fullPath))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storedName,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(storedName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        return Task.CompletedTask;
    }

    private string ResolveSafePath(string storedName)
    {
        var fileName = Path.GetFileName(storedName);
        var combined = Path.GetFullPath(Path.Combine(_rootDirectory, fileName));
        if (!combined.StartsWith(_rootDirectory, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid storage path.");
        }

        return combined;
    }
}
