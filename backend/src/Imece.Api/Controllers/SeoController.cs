using System.Text;
using System.Xml;
using Imece.Application.Features.Growth;
using Imece.Domain.Listings;
using Imece.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Imece.Api.Controllers;

public sealed class SiteOptions
{
    public const string Section = "Site";
    /// <summary>Sitenin herkese açık adresi (örn. https://imece.com.tr). Site haritasındaki bağlantılar bununla kurulur.</summary>
    public string BaseUrl { get; set; } = "http://localhost:3000";
}

/// <summary>
/// sitemap.xml: arama motorlarına taranacak sayfaların listesi. Sabit sayfalar + yayındaki gerçek ilanlar.
/// Ön kayıt modunda ilanlar örnek olduğu için listeye eklenmez (detay sayfaları da noindex'tir).
/// Her sayfa için Türkçe ve İngilizce (?lang=en) karşılığı hreflang ile belirtilir.
/// </summary>
[ApiController]
public sealed class SeoController(AppDbContext db, IOptions<SiteOptions> site, IOptions<LaunchOptions> launch) : ControllerBase
{
    private static readonly (string Path, string ChangeFreq, string Priority)[] StaticPages =
    [
        ("/", "daily", "1.0"),
        ("/ilanlar", "daily", "0.9"),
        ("/on-kayit", "weekly", "0.8"),
        ("/firma-talep", "weekly", "0.8"),
        ("/kvkk", "yearly", "0.2"),
        ("/kullanim-sozlesmesi", "yearly", "0.2"),
    ];

    [HttpGet("/sitemap.xml")]
    [ResponseCache(Duration = 3600)]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        var baseUrl = site.Value.BaseUrl.TrimEnd('/');
        var listings = launch.Value.PreLaunchMode
            ? []
            : await db.Listings.AsNoTracking()
                .Where(l => l.Status == ListingStatus.Published)
                .OrderByDescending(l => l.CreatedAt)
                .Select(l => new { l.Id, l.CreatedAt })
                .Take(45_000) // tek dosyada en fazla 50.000 adres olabilir
                .ToListAsync(ct);

        var sb = new StringBuilder();
        await using (var w = XmlWriter.Create(sb, new XmlWriterSettings { Indent = true, Async = true, Encoding = Encoding.UTF8 }))
        {
            const string ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
            const string xhtml = "http://www.w3.org/1999/xhtml";
            await w.WriteStartDocumentAsync();
            w.WriteStartElement("urlset", ns);
            w.WriteAttributeString("xmlns", "xhtml", null, xhtml);

            void Url(string path, string? lastmod, string changefreq, string priority)
            {
                var loc = baseUrl + path;
                w.WriteStartElement("url", ns);
                w.WriteElementString("loc", ns, loc);
                if (lastmod is not null) w.WriteElementString("lastmod", ns, lastmod);
                w.WriteElementString("changefreq", ns, changefreq);
                w.WriteElementString("priority", ns, priority);
                foreach (var (lang, href) in new[] { ("tr", loc), ("en", $"{loc}?lang=en"), ("x-default", loc) })
                {
                    w.WriteStartElement("xhtml", "link", xhtml);
                    w.WriteAttributeString("rel", "alternate");
                    w.WriteAttributeString("hreflang", lang);
                    w.WriteAttributeString("href", href);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }

            foreach (var (path, freq, priority) in StaticPages) Url(path, null, freq, priority);
            foreach (var l in listings) Url($"/ilanlar/{l.Id}", l.CreatedAt.ToString("yyyy-MM-dd"), "weekly", "0.7");

            w.WriteEndElement();
            await w.WriteEndDocumentAsync();
        }

        // StringBuilder UTF-16 bildirir; tarayıcılar ve botlar için bildirimi UTF-8 olarak düzelt.
        var xml = sb.ToString().Replace("encoding=\"utf-16\"", "encoding=\"utf-8\"");
        return Content(xml, "application/xml; charset=utf-8");
    }
}
