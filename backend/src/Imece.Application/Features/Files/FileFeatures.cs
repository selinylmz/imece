using Imece.Application.Abstractions;
using Imece.Application.Common;
using Imece.Domain.Files;
using Imece.Domain.Users;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Imece.Application.Features.Files;

public sealed record UploadedFileDto(Guid Id, string ContentType, long SizeBytes);

/// <summary>Yüklemede uygulanan sınırlar. Değerler kasıtlı olarak kodda: yapılandırmayla gevşetilmesi güvenlik açığı olur.</summary>
public static class FileRules
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    /// <summary>Bir firmanın 24 saatte yükleyebileceği, henüz ilana bağlanmamış görsel sayısı (kötüye kullanıma karşı).</summary>
    public const int MaxPendingUploadsPerDay = 60;
    public static readonly TimeSpan OrphanLifetime = TimeSpan.FromHours(24);

    /// <summary>
    /// Dosya türünü uzantıya veya tarayıcının söylediği Content-Type'a değil, dosyanın ilk baytlarına (imza) bakarak belirler.
    /// Böylece adı .jpg olan bir HTML/script dosyası görsel diye kabul edilip sunulamaz.
    /// </summary>
    public static string? DetectImageType(ReadOnlySpan<byte> h)
    {
        if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) return "image/jpeg";
        if (h.Length >= 8 && h[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return "image/png";
        if (h.Length >= 12 && h[..4].SequenceEqual("RIFF"u8) && h[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}

// ---------------- Yükleme ----------------

public sealed record UploadListingImageCommand(Stream Content, long Length) : IRequest<UploadedFileDto>, IRequireRole
{
    public UserRole RequiredRole => UserRole.Firm;
}

public sealed class UploadListingImageHandler(IAppDbContext db, ICurrentUser current, IClock clock, IFileStorage storage)
    : IRequestHandler<UploadListingImageCommand, UploadedFileDto>
{
    public async Task<UploadedFileDto> Handle(UploadListingImageCommand c, CancellationToken ct)
    {
        if (c.Length <= 0) throw new BadRequestException("Dosya boş.", "file.empty");
        if (c.Length > FileRules.MaxImageBytes)
            throw new BadRequestException("Görsel en fazla 5 MB olabilir.", "file.too_large", new { maxMb = FileRules.MaxImageBytes / 1024 / 1024 });

        var since = clock.UtcNow - FileRules.OrphanLifetime;
        var pending = await db.StoredFiles.CountAsync(f => f.OwnerId == current.UserId && f.AttachedAt == null && f.CreatedAt > since, ct);
        if (pending >= FileRules.MaxPendingUploadsPerDay)
            throw new TooManyRequestsException("Çok fazla görsel yüklediniz. Lütfen daha sonra tekrar deneyin.", "file.upload_limit");

        // En fazla 5 MB olduğu için belleğe almak güvenli; imzayı okuyup aynı veriyi depolamaya yazarız.
        using var buffer = new MemoryStream((int)c.Length);
        await c.Content.CopyToAsync(buffer, ct);
        if (buffer.Length > FileRules.MaxImageBytes)
            throw new BadRequestException("Görsel en fazla 5 MB olabilir.", "file.too_large", new { maxMb = FileRules.MaxImageBytes / 1024 / 1024 });

        var contentType = FileRules.DetectImageType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)))
            ?? throw new BadRequestException("Yalnızca JPG, PNG veya WebP görsel yüklenebilir.", "file.unsupported_type");

        var file = StoredFile.Create(current.UserId, contentType, buffer.Length, clock.UtcNow);
        buffer.Position = 0;
        await storage.SaveAsync(file.Id, buffer, ct);

        db.StoredFiles.Add(file);
        await db.SaveChangesAsync(ct);
        return new UploadedFileDto(file.Id, file.ContentType, file.SizeBytes);
    }
}

// ---------------- Okuma ----------------

public sealed record FileContent(Stream Content, string ContentType, long Length);

public sealed record GetFileQuery(Guid Id) : IRequest<FileContent>;

public sealed class GetFileHandler(IAppDbContext db, IFileStorage storage) : IRequestHandler<GetFileQuery, FileContent>
{
    public async Task<FileContent> Handle(GetFileQuery q, CancellationToken ct)
    {
        var file = await db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == q.Id, ct)
            ?? throw new NotFoundException("Dosya", q.Id, "file.not_found");
        var stream = await storage.OpenReadAsync(file.Id, ct) ?? throw new NotFoundException("Dosya", q.Id, "file.not_found");
        return new FileContent(stream, file.ContentType, file.SizeBytes);
    }
}

// ---------------- İlana bağlama ----------------

/// <summary>İlan oluşturma ve görsel güncelleme komutlarının ortak adımı.</summary>
internal static class ListingImageBinder
{
    /// <summary>
    /// Verilen görsellerin bu firmaya ait olduğunu doğrular ve onları "bağlı" işaretler.
    /// Başka bir firmanın yüklediği görselin kimliği tahmin edilip ilana eklenemez.
    /// </summary>
    public static async Task AttachAsync(IAppDbContext db, Guid firmId, IReadOnlyList<Guid> imageIds, DateTime now,
        IReadOnlyCollection<Guid>? alreadyOnListing, CancellationToken ct)
    {
        if (imageIds.Count == 0) return;
        var ids = imageIds.Distinct().ToList();
        var files = await db.StoredFiles.Where(f => ids.Contains(f.Id)).ToListAsync(ct);

        foreach (var id in ids)
        {
            var file = files.FirstOrDefault(f => f.Id == id);
            var usable = file is not null && file.OwnerId == firmId &&
                         (file.AttachedAt is null || alreadyOnListing?.Contains(id) == true);
            if (!usable) throw new BadRequestException("Görsellerden biri bulunamadı. Lütfen yeniden yükleyin.", "listing.invalid_image");
            file!.Attach(now);
        }
    }

    /// <summary>İlandan çıkarılan görseller sahipsiz kalır; temizlik işi bunları siler.</summary>
    public static async Task DetachAsync(IAppDbContext db, IEnumerable<Guid> removedIds, CancellationToken ct)
    {
        var ids = removedIds.ToList();
        if (ids.Count == 0) return;
        var files = await db.StoredFiles.Where(f => ids.Contains(f.Id)).ToListAsync(ct);
        files.ForEach(f => f.Detach());
    }
}

// ---------------- Temizlik ----------------

/// <summary>Hiçbir ilana bağlanmamış, 24 saatten eski görselleri depolamadan ve veritabanından siler.</summary>
public sealed record DeleteOrphanFilesCommand : IRequest<int>;

public sealed class DeleteOrphanFilesHandler(IAppDbContext db, IClock clock, IFileStorage storage)
    : IRequestHandler<DeleteOrphanFilesCommand, int>
{
    public async Task<int> Handle(DeleteOrphanFilesCommand c, CancellationToken ct)
    {
        var cutoff = clock.UtcNow - FileRules.OrphanLifetime;
        var orphans = await db.StoredFiles
            .Where(f => f.AttachedAt == null && f.CreatedAt < cutoff)
            .OrderBy(f => f.CreatedAt).Take(500).ToListAsync(ct);

        foreach (var file in orphans)
        {
            await storage.DeleteAsync(file.Id, ct);
            db.StoredFiles.Remove(file);
        }
        await db.SaveChangesAsync(ct);
        return orphans.Count;
    }
}
