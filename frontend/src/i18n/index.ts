import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import tr from './locales/tr.json';
import en from './locales/en.json';

/**
 * Arayüz metinleri dil dosyalarından gelir (src/i18n/locales/*.json).
 * Yeni bir dil eklemek için: aynı anahtarlarla bir json dosyası oluştur, "resources" ve "languages" listesine ekle.
 * Sunucu hataları da kod olarak gelir (örn. "listing.insufficient_quantity") ve errors.codes.* altından çevrilir.
 */
export const languages = [
  { code: 'tr', label: 'TR', name: 'Türkçe' },
  { code: 'en', label: 'EN', name: 'English' },
] as const;

export type Language = (typeof languages)[number]['code'];

const STORAGE_KEY = 'imece.lang';
export const defaultLanguage: Language = 'tr';

/** Öncelik: adresteki ?lang= (arama motorları ve paylaşılan linkler için) → daha önce seçilen dil → tarayıcı dili → Türkçe. */
function initialLanguage(): Language {
  const fromUrl = new URLSearchParams(location.search).get('lang');
  if (fromUrl === 'tr' || fromUrl === 'en') return fromUrl;
  const saved = localStorage.getItem(STORAGE_KEY);
  if (saved === 'tr' || saved === 'en') return saved;
  return navigator.language?.toLowerCase().startsWith('tr') ? 'tr' : navigator.language ? 'en' : defaultLanguage;
}

void i18n.use(initReactI18next).init({
  resources: { tr: { translation: tr }, en: { translation: en } },
  lng: initialLanguage(),
  fallbackLng: defaultLanguage,
  interpolation: { escapeValue: false }, // React zaten XSS'e karşı kaçış yapar
  returnObjects: true,
});

// Seçim kalıcı olsun; ekran okuyucular ve tarayıcı çevirisi doğru dili bilsin.
const applyLanguage = (lng: string) => {
  localStorage.setItem(STORAGE_KEY, lng);
  document.documentElement.lang = lng;
};
applyLanguage(i18n.language);
i18n.on('languageChanged', applyLanguage);

export default i18n;

/** Tarih ve para biçimlendirme için etkin dilin yerel ayarı (tr → tr-TR, en → en-GB). */
export const locale = () => (i18n.language === 'tr' ? 'tr-TR' : 'en-GB');
