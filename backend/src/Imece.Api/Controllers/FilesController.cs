using Imece.Application.Features.Files;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;

namespace Imece.Api.Controllers;

[ApiController]
[Route("api/files")]
public sealed class FilesController(ISender mediator) : ControllerBase
{
    /// <summary>
    /// İlan görseli yükler (multipart/form-data, alan adı "file"). Dönen kimlik ilan oluşturulurken
    /// veya görseller güncellenirken gönderilir. Görsel 24 saat içinde bir ilana bağlanmazsa silinir.
    /// </summary>
    [Authorize(Roles = "Firm")]
    [HttpPost("listing-images")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [RequestSizeLimit(FileRules.MaxImageBytes + 64 * 1024)] // biraz pay: multipart başlıkları
    [RequestFormLimits(MultipartBodyLengthLimit = FileRules.MaxImageBytes + 64 * 1024)]
    public async Task<UploadedFileDto> UploadListingImage(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await mediator.Send(new UploadListingImageCommand(stream, file.Length), ct);
    }

    /// <summary>
    /// Görseli döner. Kimlik rastgele ve içerik hiç değişmediği için tarayıcı / CDN bir yıl önbellekte tutabilir.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var file = await mediator.Send(new GetFileQuery(id), ct);
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        // Tarayıcı türü tahmin etmeye çalışmasın ve dosya içinde script çalışamasın (yüklenen içeriğe karşı ek savunma).
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.ContentSecurityPolicy = "default-src 'none'; img-src 'self'; style-src 'unsafe-inline'";
        return File(file.Content, file.ContentType, enableRangeProcessing: false,
            lastModified: null, entityTag: new EntityTagHeaderValue($"\"{id:N}\""));
    }
}
