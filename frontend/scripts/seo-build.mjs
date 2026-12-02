// Derleme sonrası SEO adımı (npm run build sonunda çalışır).
//
// Neden: Site tek sayfalık bir React uygulaması; içerik tarayıcıda JavaScript ile oluşur. Google JavaScript'i
// çalıştırır ama WhatsApp, Facebook, LinkedIn gibi link önizleme botları çalıştırmaz, sadece ham HTML'e bakar.
// Bu script her herkese açık sayfa için dist/<yol>/index.html üretir ve <head> içine o sayfanın başlığını,
// açıklamasını, paylaşım (Open Graph) etiketlerini, canonical ve hreflang bağlantılarını yazar.
// Ayrıca robots.txt dosyasını sitenin gerçek adresiyle oluşturur.
//
// Sitenin adresi SITE_URL (veya VITE_SITE_URL) ortam değişkeniyle verilir; örn. SITE_URL=https://imece.com.tr
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const dist = join(root, 'dist');
const site = (process.env.SITE_URL || process.env.VITE_SITE_URL || 'http://localhost:3000').replace(/\/$/, '');
const tr = JSON.parse(readFileSync(join(root, 'src/i18n/locales/tr.json'), 'utf8'));

/** Herkese açık sayfalar: yol → dil dosyasındaki seo anahtarı. noindex: arama sonuçlarında çıkmasın. */
const pages = [
  { path: '/', key: 'home' },
  { path: '/ilanlar', key: 'listings' },
  { path: '/on-kayit', key: 'waitlist' },
  { path: '/firma-talep', key: 'firm_lead' },
  { path: '/kvkk', key: 'kvkk' },
  { path: '/kullanim-sozlesmesi', key: 'terms' },
  { path: '/giris', key: 'login', noindex: true },
  { path: '/kayit', key: 'register', noindex: true },
  { path: '/sifremi-unuttum', key: 'forgot', noindex: true },
];

const esc = (s) => s.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

function headFor({ path, key, noindex }) {
  const raw = tr.seo[key].title;
  const title = key === 'home' ? raw : `${raw}${tr.seo.title_suffix}`;
  const description = tr.seo[key].description;
  const url = `${site}${path === '/' ? '/' : path}`;
  const tags = [
    `<title>${esc(title)}</title>`,
    `<meta name="description" content="${esc(description)}" />`,
    `<meta name="robots" content="${noindex ? 'noindex, nofollow' : 'index, follow'}" />`,
    `<link rel="canonical" href="${url}" />`,
    `<link rel="alternate" hreflang="tr" href="${url}" />`,
    `<link rel="alternate" hreflang="en" href="${url}?lang=en" />`,
    `<link rel="alternate" hreflang="x-default" href="${url}" />`,
    `<meta property="og:type" content="website" />`,
    `<meta property="og:site_name" content="imece" />`,
    `<meta property="og:locale" content="tr_TR" />`,
    `<meta property="og:locale:alternate" content="en_GB" />`,
    `<meta property="og:title" content="${esc(title)}" />`,
    `<meta property="og:description" content="${esc(description)}" />`,
    `<meta property="og:url" content="${url}" />`,
    `<meta property="og:image" content="${site}/og-image.png" />`,
    `<meta property="og:image:width" content="1200" />`,
    `<meta property="og:image:height" content="630" />`,
    `<meta property="og:image:alt" content="${esc(tr.seo.home.title)}" />`,
    `<meta name="twitter:card" content="summary_large_image" />`,
  ];
  if (key === 'home') {
    // Kuruluş ve web sitesi kimliği; sık sorulan sorular React tarafında sayfaya eklenir.
    const ld = {
      '@context': 'https://schema.org',
      '@graph': [
        { '@type': 'Organization', '@id': `${site}/#organization`, name: 'imece', url: site, logo: `${site}/favicon.svg` },
        { '@type': 'WebSite', '@id': `${site}/#website`, name: 'imece', url: site, inLanguage: 'tr-TR' },
      ],
    };
    // id="ld-page": tarayıcıda React aynı bloğu (sık sorulan sorular eklenmiş haliyle) değiştirir, iki kez yazılmaz.
    tags.push(`<script type="application/ld+json" id="ld-page">${JSON.stringify(ld)}</script>`);
  }
  return tags.map((t) => `    ${t}`).join('\n');
}

const template = readFileSync(join(dist, 'index.html'), 'utf8');
const block = /<!-- seo:start[\s\S]*?<!-- seo:end -->/;
if (!block.test(template)) throw new Error('index.html içinde <!-- seo:start --> ... <!-- seo:end --> bloğu bulunamadı');

for (const page of pages) {
  const html = template.replace(block, headFor(page).trimStart());
  const file = page.path === '/' ? join(dist, 'index.html') : join(dist, page.path, 'index.html');
  mkdirSync(dirname(file), { recursive: true });
  writeFileSync(file, html, 'utf8');
}

const robots = `# imece — arama motoru kuralları
User-agent: *
Allow: /
Disallow: /api/
Disallow: /yonetim
Disallow: /firma/
Disallow: /islerim
Disallow: /giris
Disallow: /kayit
Disallow: /sifremi-unuttum

Sitemap: ${site}/sitemap.xml
`;
writeFileSync(join(dist, 'robots.txt'), robots, 'utf8');

console.log(`SEO: ${pages.length} sayfa + robots.txt üretildi (site: ${site})`);
