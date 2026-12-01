import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import tr from './locales/tr.json';

/**
 * Arayüz metinleri dil dosyalarından gelir (src/i18n/locales/*.json).
 * Yeni bir dil eklemek için: en.json gibi bir dosya oluştur, aşağıdaki "resources" içine ekle.
 * Anahtarlar her dilde aynıdır; yalnızca değerler çevrilir.
 */
export const defaultLanguage = 'tr';

void i18n.use(initReactI18next).init({
  resources: { tr: { translation: tr } },
  lng: defaultLanguage,
  fallbackLng: defaultLanguage,
  interpolation: { escapeValue: false }, // React zaten XSS'e karşı kaçış yapar
  returnObjects: true,
});

export default i18n;

/** Tarih ve para biçimlendirme için etkin dilin yerel ayarı (tr → tr-TR). */
export const locale = () => (i18n.language === 'tr' ? 'tr-TR' : i18n.language);
