// Dil dosyalarını doğrular: iki dilde anahtarlar aynı mı, örnek hata kodları doğru çevriliyor mu?
// Çalıştırma: node scripts/check-i18n.mjs
import { readFileSync } from 'node:fs';
import i18next from 'i18next';

const load = (lng) => JSON.parse(readFileSync(new URL(`../src/i18n/locales/${lng}.json`, import.meta.url), 'utf8'));
const tr = load('tr');
const en = load('en');

const keys = (o, p = '') =>
  Object.entries(o).flatMap(([k, v]) => (v && typeof v === 'object' && !Array.isArray(v) ? keys(v, `${p}${k}.`) : [`${p}${k}`]));
const a = new Set(keys(tr));
const b = new Set(keys(en));
const missing = [...[...a].filter((k) => !b.has(k)).map((k) => `en eksik: ${k}`), ...[...b].filter((k) => !a.has(k)).map((k) => `tr eksik: ${k}`)];

await i18next.init({ resources: { tr: { translation: tr }, en: { translation: en } }, lng: 'tr', interpolation: { escapeValue: false } });

const samples = [
  ['errors.codes.auth.invalid_credentials', {}],
  ['errors.codes.listing.insufficient_quantity', { remaining: 10 }],
  ['errors.codes.verification.invalid_code', { left: 3 }],
  ['errors.codes.assignment.invalid_transition', { from: 'Shipped', to: 'Funded' }],
  ['errors.validation.InclusiveBetweenValidator', { field: '$FIELD', From: 1, To: 5 }],
];

for (const lng of ['tr', 'en']) {
  const t = i18next.getFixedT(lng);
  console.log(`\n[${lng}]`);
  for (const [key, args] of samples) {
    const a2 = { ...args };
    if (a2.field === '$FIELD') a2.field = t('errors.fields.Score');
    console.log(`  ${t(key, a2)}`);
  }
}

console.log(`\nAnahtar sayısı: tr=${a.size} en=${b.size}`);
if (missing.length) {
  console.log(missing.join('\n'));
  process.exit(1);
}
console.log('İki dil dosyası eşleşiyor.');
