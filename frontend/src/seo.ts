import { useEffect } from 'react';
import { useTranslation } from 'react-i18next';

/**
 * Sayfa bazında SEO: başlık, açıklama, paylaşım önizlemesi (Open Graph), canonical, dil alternatifleri (hreflang),
 * indeksleme izni (robots) ve yapılandırılmış veri (JSON-LD). Metinler dil dosyasındaki seo.* anahtarlarından gelir.
 *
 * Not: Bu hook tarayıcıda çalışır (Google JavaScript'i çalıştırıp bunları görür). WhatsApp / Facebook önizleme botları
 * JavaScript çalıştırmadığı için aynı etiketler derleme sırasında her sayfanın statik HTML'ine de yazılır
 * (scripts/seo-build.mjs).
 */

/** Sitenin canlı adresi. Derlemede VITE_SITE_URL ile verilir (örn. https://imece.com.tr). */
export const siteUrl = (import.meta.env.VITE_SITE_URL as string | undefined)?.replace(/\/$/, '') || location.origin;

export type SeoPage =
  | 'home'
  | 'listings'
  | 'listing_detail'
  | 'waitlist'
  | 'firm_lead'
  | 'kvkk'
  | 'terms'
  | 'login'
  | 'register'
  | 'forgot'
  | 'private';

interface SeoOptions {
  page: SeoPage;
  /** Başlık / açıklamadaki {{değişkenler}} (örn. ilan adı). */
  values?: Record<string, string | number>;
  /** true: arama motorları bu sayfayı indekslemesin (giriş, panel, örnek ilan detayı...). */
  noindex?: boolean;
  /** Sayfaya özel schema.org verisi. */
  jsonLd?: object | null;
}

export function useSeo({ page, values = {}, noindex = false, jsonLd = null }: SeoOptions) {
  const { t, i18n } = useTranslation();
  const key = JSON.stringify(values);
  const ld = JSON.stringify(jsonLd);

  useEffect(() => {
    const lang = i18n.language;
    const rawTitle = t(`seo.${page}.title`, values);
    const title = page === 'home' ? rawTitle : `${rawTitle}${t('seo.title_suffix')}`;
    const description = t(`seo.${page}.description`, values);
    const path = location.pathname;
    const canonical = `${siteUrl}${path}`;

    document.title = title;
    setMeta('name', 'description', description);
    setMeta('name', 'robots', noindex ? 'noindex, nofollow' : 'index, follow');

    setMeta('property', 'og:type', 'website');
    setMeta('property', 'og:site_name', t('seo.site_name'));
    setMeta('property', 'og:title', title);
    setMeta('property', 'og:description', description);
    setMeta('property', 'og:url', canonical);
    setMeta('property', 'og:image', `${siteUrl}/og-image.png`);
    setMeta('property', 'og:locale', lang === 'tr' ? 'tr_TR' : 'en_GB');
    setMeta('name', 'twitter:card', 'summary_large_image');

    setLink('canonical', canonical);
    // Aynı sayfanın diğer dildeki adresi: ?lang=en (varsayılan dil Türkçe).
    setLink('alternate', canonical, 'tr');
    setLink('alternate', `${canonical}?lang=en`, 'en');
    setLink('alternate', canonical, 'x-default');

    setJsonLd(jsonLd);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [page, key, noindex, ld, i18n.language, t]);
}

function setMeta(attr: 'name' | 'property', name: string, content: string) {
  let el = document.head.querySelector<HTMLMetaElement>(`meta[${attr}="${name}"]`);
  if (!el) {
    el = document.createElement('meta');
    el.setAttribute(attr, name);
    document.head.appendChild(el);
  }
  el.content = content;
}

function setLink(rel: string, href: string, hreflang?: string) {
  const selector = hreflang ? `link[rel="${rel}"][hreflang="${hreflang}"]` : `link[rel="${rel}"]:not([hreflang])`;
  let el = document.head.querySelector<HTMLLinkElement>(selector);
  if (!el) {
    el = document.createElement('link');
    el.rel = rel;
    if (hreflang) el.hreflang = hreflang;
    document.head.appendChild(el);
  }
  el.href = href;
}

function setJsonLd(data: object | null) {
  const id = 'ld-page';
  document.getElementById(id)?.remove();
  if (!data) return;
  const el = document.createElement('script');
  el.type = 'application/ld+json';
  el.id = id;
  el.textContent = JSON.stringify(data);
  document.head.appendChild(el);
}

/** Kuruluş + web sitesi bilgisi: Google'ın marka panelinde ve sonuçlarda kullandığı temel kimlik. */
export const organizationLd = () => ({
  '@type': 'Organization',
  '@id': `${siteUrl}/#organization`,
  name: 'imece',
  url: siteUrl,
  logo: `${siteUrl}/favicon.svg`,
  image: `${siteUrl}/og-image.png`,
});

export const websiteLd = (lang: string) => ({
  '@type': 'WebSite',
  '@id': `${siteUrl}/#website`,
  name: 'imece',
  url: siteUrl,
  inLanguage: lang === 'tr' ? 'tr-TR' : 'en',
  publisher: { '@id': `${siteUrl}/#organization` },
});
