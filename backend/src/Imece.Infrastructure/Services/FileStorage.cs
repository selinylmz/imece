using Imece.Application.Abstractions;
using Imece.Application.Features.Files;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Imece.Infrastructure.Services;

public sealed class FileStorageOptions
{
    public const string Section = "FileStorage";
    /// <summary>Dosyaların yazılacağı klasör. Docker'da kalıcı bir volume'a bağlanır (/data/uploads).</summary>
    public string RootPath { get; set; } = "uploads";
}

/// <summary>
/// Yerel disk adaptörü. Dosya adı yalnızca Guid'den üretilir; ilk iki karaktere göre alt klasöre bölünür
/// (tek klasörde yüz binlerce dosya birikmesin). Yedekleme: bu klasör veritabanıyla birlikte yedeklenmelidir.
/// </summary>
internal sealed class LocalFileStorage(IOptions<FileStorageOptions> options) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(options.Value.RootPath);

    private string PathFor(Guid id)
    {
        var name = id.ToString("N");
        return Path.Combine(_root, name[..2], name);
    }

    public async Task SaveAsync(Guid id, Stream content, CancellationToken ct)
    {
        var path = PathFor(id);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Önce geçici dosyaya yaz, sonra taşı: yarım kalmış bir yazma hiçbir zaman geçerli dosya gibi görünmez.
        var temp = path + ".tmp";
        await using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            await content.CopyToAsync(file, ct);
        File.Move(temp, path, overwrite: true);
    }

    public Task<Stream?> OpenReadAsync(Guid id, CancellationToken ct)
    {
        var path = PathFor(id);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var path = PathFor(id);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }
}

/// <summary>Saatte bir, hiçbir ilana bağlanmamış eski görselleri siler.</summary>
internal sealed class OrphanFileCleanupJob(IServiceScopeFactory scopeFactory, ILogger<OrphanFileCleanupJob> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var count = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new DeleteOrphanFilesCommand(), stoppingToken);
                if (count > 0) logger.LogInformation("{Count} sahipsiz görsel silindi", count);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(ex, "Sahipsiz görsel temizliği başarısız");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
