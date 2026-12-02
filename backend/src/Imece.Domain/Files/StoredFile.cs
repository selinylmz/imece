using Imece.Domain.Common;

namespace Imece.Domain.Files;

/// <summary>
/// Kullanıcının yüklediği bir dosyanın (şimdilik ilan görselleri) kaydı. Dosyanın kendisi depolamada
/// (disk / S3) durur; burada sahibi, türü, boyutu ve bir yere bağlanıp bağlanmadığı tutulur.
///
/// Yaşam döngüsü: görsel ilan kaydedilmeden önce yüklenir (form doldurulurken). İlan kaydedilince
/// <see cref="Attach"/> çağrılır. Hiçbir ilana bağlanmayan (form yarıda bırakılmış) dosyalar
/// bir gün sonra arka plan işiyle silinir; böylece depolama sahipsiz dosyalarla dolmaz.
/// </summary>
public sealed class StoredFile : Entity
{
    public Guid OwnerId { get; private set; }
    public string ContentType { get; private set; } = default!;
    public long SizeBytes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? AttachedAt { get; private set; }

    /// <summary>
    /// Başkasına ait, serbest lisanslı bir görselse (örn. Creative Commons) fotoğrafçı ve lisans
    /// ("Aine D · CC BY-SA 2.0"). Bu lisanslar görselin yanında kaynak gösterilmesini şart koşar.
    /// Firmaların kendi yüklediği görsellerde boştur.
    /// </summary>
    public string? Credit { get; private set; }
    public string? SourceUrl { get; private set; }

    private StoredFile() { }

    public void SetCredit(string credit, string sourceUrl)
    {
        Credit = credit;
        SourceUrl = sourceUrl;
    }

    public static StoredFile Create(Guid ownerId, string contentType, long sizeBytes, DateTime now) => new()
    {
        OwnerId = ownerId,
        ContentType = contentType,
        SizeBytes = sizeBytes,
        CreatedAt = now
    };

    public void Attach(DateTime now) => AttachedAt ??= now;

    /// <summary>İlandan çıkarılan görsel sahipsiz sayılır ve temizlik işi tarafından silinir.</summary>
    public void Detach() => AttachedAt = null;
}
