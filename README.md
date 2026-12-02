# imece

Atölye ve firmaların parça başı işlerini (örgü, paketleme, nikah şekeri, montaj…) evden çalışan
üreticilere **güvenli, sözleşmeli ve kayıtlı** biçimde dağıttığı platform.
Facebook gruplarında elle yürüyen süreci (ilan → demo → adet paylaşımı → kargo → ödeme) dijitalleştirir ve
eksik olan katmanı ekler: **escrow ödeme, e-imzalı eser sözleşmesi, kalite kabulü, uyuşmazlık ve puanlama.**

## Mimari

```mermaid
flowchart LR
    web["React SPA<br/>(Vite + TS)"] -->|/api/*| api
    web -->|/api/contracts/*| cs
    subgraph dotnet[".NET 10 — modüler monolit"]
      api["Imece.Api<br/>Controllers"] --> app["Application<br/>CQRS / MediatR"] --> dom["Domain<br/>Aggregate'ler"]
      app --> infra["Infrastructure<br/>EF Core, Outbox, JWT"]
    end
    subgraph java["Java 21 — Spring Boot"]
      cs["contract-service<br/>Sözleşme + OTP + kanıt kaydı"]
    end
    infra -->|core şeması| pg[(PostgreSQL)]
    cs -->|contract şeması| pg
    infra -- "assignment.quantity-assigned" --> mq{{RabbitMQ}}
    mq --> cs
    cs -- "contract.signed" --> mq
    mq --> infra
```

| Katman | Teknoloji | Neden |
| --- | --- | --- |
| Ana API | .NET 10, ASP.NET Core, EF Core, MediatR, FluentValidation | İş kurallarının çoğu burada. Clean Architecture + DDD |
| Sözleşme servisi | Java 21, Spring Boot 3.5, Spring Data JPA, Flyway, Spring AMQP | Sınırları net, denetim (audit) ağırlıklı ayrı bir alt alan |
| Veritabanı | PostgreSQL 16 | Tek sunucu, servis başına ayrı şema (`core`, `contract`) |
| Mesajlaşma | RabbitMQ (topic exchange `imece.events`) | Servisler birbirini senkron çağırmaz |
| Ön yüz | React 18, TypeScript, React Router, TanStack Query | |

### Mülakatta anlatılabilecek tasarım kararları

- **Clean Architecture:** `Domain` hiçbir pakete bağımlı değil. `Application` sadece port (arayüz) bilir:
  `IPaymentGateway`, `ISmsSender`, `IClock`… Ödeme sağlayıcısı değişse domain kodu değişmez.
- **Zengin domain modeli + durum makinesi:** `Assignment` aggregate'indeki her durum geçişi bir metottur
  (`ApproveDemo`, `AssignQuantity`, `ShipProduct`, `Review`…). Geçersiz bir geçiş `DomainException` fırlatır.
  Durumlar iş analizindeki diyagramla birebir aynıdır.
- **CQRS (MediatR):** Komutlar aggregate üzerinden yazar, sorgular `AsNoTracking` projeksiyonla okur.
  Pipeline behavior'larla rol yetkisi (`IRequireRole`) ve FluentValidation her istekte merkezi olarak uygulanır.
- **Domain event → Transactional Outbox → RabbitMQ:** Adet atandığında domain olayı `SaveChanges` içinde
  yakalanır ve outbox tablosuna **iş verisiyle aynı transaction'da** yazılır. Arka plan servisi
  `FOR UPDATE SKIP LOCKED` ile okuyup yayınlar. Böylece "DB'ye yazıldı ama mesaj gitmedi" sorunu oluşmaz.
- **Idempotent tüketiciler:** Java tarafı `assignment_id` üzerindeki unique kısıtla, .NET tarafı
  `MarkContractSigned` ile aynı mesajın iki kez işlenmesine dayanıklıdır (teslim garantisi at-least-once).
- **Optimistic concurrency:** `Listing` ve `Assignment` PostgreSQL `xmin` ile versiyonlanır. İki firma
  kullanıcısı aynı anda son adetleri atamaya çalışırsa ikincisi 409 alır, adet aşımı olmaz.
- **Hukuki çerçeve koda gömülü:** Eser sözleşmesi (TBK 470) şablonu sürümlüdür. İmza basit elektronik
  imzadır (SMS OTP) ve her imza için zaman, IP, cihaz, metnin SHA-256 özeti ve OTP kaydı saklanır.
  `signature_evidence` tablosu bir **trigger ile UPDATE/DELETE'e kapalıdır** (append-only).
- **KVKK:** TC kimlik düz metin saklanmaz, HMAC-SHA256 ile tuzlanmış özeti tutulur (benzersizlik kontrolü
  için). IBAN, ASP.NET Data Protection ile şifrelenir; anahtarlar veritabanında saklanır.
- **İş kuralları domain'de:** 18 yaş sınırı, TC kimlik checksum'ı, kişi başı min/maks adet, kısmi redde
  gerekçe zorunluluğu, kabul süresi dolunca otomatik kabul (arka plan işi), komisyonun firmadan alınması.
- **İlan görselleri:** Görsel form kaydedilmeden önce yüklenir, ilana yalnızca kimliği bağlanır (en fazla 6, ilki kapak).
  Tarayıcı fotoğrafı 1600 piksele küçültüp JPEG olarak yeniden kodlar; böylece telefon fotoğrafındaki GPS konumu
  (EXIF) silinir. Sunucu dosya türünü uzantıya değil **ilk baytlarına** bakarak belirler (adı .jpg olan bir script kabul
  edilmez), firma başına günlük sınır uygular ve dosyayı `nosniff` + kısıtlı CSP ile sunar. Depolama `IFileStorage`
  portunun arkasındadır (şimdilik yerel disk / Docker volume, ileride S3 uyumlu depolama). 24 saat içinde ilana
  bağlanmayan görseller arka plan işiyle silinir.
- **Tek hata biçimi:** İki servis de RFC 7807 ProblemDetails döner; ön yüz hatayı tek fonksiyonla gösterir.

## Çalıştırma

### Docker ile (önerilen)

```bash
docker compose up --build
```

| Adres | Ne |
| --- | --- |
| http://localhost:3000 | Uygulama |
| http://localhost:5080/scalar | .NET API dokümantasyonu (OpenAPI) |
| http://localhost:8081/actuator/health | Sözleşme servisi sağlık kontrolü |
| http://localhost:15672 | RabbitMQ paneli (guest / guest) |

### Yerelde geliştirme

```bash
docker compose up postgres rabbitmq             # sadece altyapı
cd backend && dotnet run --project src/Imece.Api # http://localhost:5080
cd contract-service && mvn spring-boot:run -Dspring-boot.run.arguments=--imece.otp.expose-in-response=true
cd frontend && npm install && npm run dev        # http://localhost:5173
```

### Testler

```bash
cd backend && dotnet test            # domain: durum makinesi, ödeme dağıtımı, TC kimlik, yaş
cd contract-service && mvn test      # imza, OTP, sözleşme şablonu
```

## Demo senaryosu

Geliştirme ortamında demo verisi otomatik yüklenir:

| Rol | Telefon | Şifre |
| --- | --- | --- |
| Firma (Demir Tekstil) | 5000000001 | Firma123! |
| İşçi (Ayşe Kaya) | 5000000002 | Isci1234! |
| İşçi (Fatma Şahin) | 5000000004 | Isci1234! |
| Yönetici | 5000000000 | Admin123! |
| Onay bekleyen firma | 5000000003 | Firma123! |

1. **İşçi** "Örgü bebek patiği" ilanına 100 adet için başvurur.
2. **Firma** İlanlarım sayfasından ilgili ilana girer ve *Demo iste*'ye basar.
3. **İşçi** demo kargo kodunu girer. **Firma** demoyu onaylar ve *Adet ata* ile adet atar.
4. Birkaç saniye içinde sözleşme Java servisinde oluşur (RabbitMQ). **İki taraf da** *SMS kodu gönder*
   ile kod alıp imzalar. Geliştirme modunda kod ekranda gösterilir.
5. Atama "Sözleşme imzalandı" durumuna geçer (`contract.signed` olayı). **Firma** *Ödemeyi bloke et* ile
   escrow'u başlatır, sonra malzeme kargo kodunu girer.
6. **İşçi** üretip partiyi kargolar. **Firma** tamamını ya da bir kısmını kabul eder veya reddeder.
   Kabul edilen adet için ödeme dağıtılır, kalanı firmaya iade edilir.
7. Ret durumunda **işçi** uyuşmazlık açabilir, **yönetici** Yönetim sayfasından karar verir.
8. Ödeme sonrası taraflar birbirini puanlar.

## Proje yapısı

```
backend/
  src/Imece.Domain           Aggregate'ler: User, Listing, Assignment, Payment, Rating
  src/Imece.Application      Komut/sorgu handler'ları, port arayüzleri, pipeline behavior'lar
  src/Imece.Infrastructure   EF Core (PostgreSQL), Outbox, RabbitMQ, JWT, Data Protection, seed
  src/Imece.Api              Controller'lar, hata yönetimi, OpenAPI
  tests/Imece.Domain.Tests   xUnit
contract-service/            Spring Boot: sözleşme, OTP, imza kanıtı, Flyway migration
frontend/                    React SPA, nginx ile servis edilir
  src/i18n/locales/tr.json   Arayüzdeki bütün metinler (react-i18next). Yeni dil = yeni json dosyası
docs/                        İş analizi bağlantısı
```

## SEO

- Her herkese açık sayfanın başlığı, açıklaması ve paylaşım önizlemesi dil dosyalarında (`seo.*`).
- `npm run build` sonunda `scripts/seo-build.mjs`, her sayfa için ayrı bir HTML üretir. Böylece JavaScript
  çalıştırmayan WhatsApp/Facebook önizleme botları da doğru başlığı ve görseli görür. `robots.txt` de burada üretilir.
- `sitemap.xml` API'den gelir: sabit sayfalar + yayındaki ilanlar, TR/EN `hreflang` bağlantılarıyla.
- Ön kayıt modunda örnek ilan detay sayfaları `noindex`'tir ve site haritasına girmez (sahte içerik indekslenmez).
- Yapılandırılmış veri: ana sayfada Organization + WebSite + FAQPage, canlı ilanlarda JobPosting.
- **Yayına alırken** sitenin adresini ver: `SITE_URL=https://alanadin.com docker compose up -d --build`

## Bilinen sınırlar ve sonraki adımlar

- Ödeme (`FakeEscrowPaymentGateway`) ve SMS (`LoggingSmsSender`) sahte adaptörlerdir. iyzico/PayTR pazaryeri
  ve Netgsm adaptörleri aynı arayüzlerle yazılmalıdır.
- NVİ KPS ile gerçek kimlik doğrulaması yapılmıyor, yalnızca algoritmik kontrol var.
- Java servisi `contract.signed` olayını commit sonrası yayınlıyor. Tam garanti için orada da outbox gerekir.
- Dead-letter queue, dağıtık izleme (OpenTelemetry) ve entegrasyon testleri (Testcontainers) eklenmeli.
- Gider pusulası üretimi (FR-17) ve kargo API entegrasyonu (FR-18) bir sonraki sürümde.
- Sözleşme metni taslaktır ve avukat onayından geçmelidir.
