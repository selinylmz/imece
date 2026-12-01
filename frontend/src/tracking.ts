import { growthApi, type Attribution } from './api/growth';

/**
 * Reklam kaynağı takibi (first-touch attribution).
 *
 * Reklam bağlantısı şöyle verilir:
 *   https://alanadin.com/?utm_source=facebook&utm_medium=paid&utm_campaign=orgu-aralik
 *
 * Ziyaretçi ilk geldiğinde bu parametreler 30 gün saklanır. Sonradan doğrudan gelse bile
 * ön kaydı, onu ilk getiren reklama yazılır. Böylece "hangi reklam kaç kayıt getirdi" ölçülür.
 * Çerez değil localStorage kullanılır ve kişisel veri içermez.
 */
const ATTRIBUTION_KEY = 'imece.attribution';
const VISITOR_KEY = 'imece.visitor';
const TTL_MS = 30 * 24 * 60 * 60 * 1000;

interface Stored extends Attribution {
  savedAt: number;
}

export function captureAttribution(): void {
  const params = new URLSearchParams(location.search);
  const source = params.get('utm_source');
  const existing = readStored();

  // Yeni bir reklam bağlantısı varsa ve eskisi yoksa (veya süresi dolduysa) kaydet.
  if (source && !existing) {
    const value: Stored = {
      source,
      medium: params.get('utm_medium'),
      campaign: params.get('utm_campaign'),
      referrer: document.referrer || null,
      savedAt: Date.now(),
    };
    localStorage.setItem(ATTRIBUTION_KEY, JSON.stringify(value));
  } else if (!existing && document.referrer && !document.referrer.startsWith(location.origin)) {
    // UTM yoksa ama başka bir siteden geldiyse (örn. google.com organik arama), onu kaynak yap.
    const host = new URL(document.referrer).hostname.replace(/^www\./, '');
    localStorage.setItem(
      ATTRIBUTION_KEY,
      JSON.stringify({ source: host, medium: 'referral', campaign: null, referrer: document.referrer, savedAt: Date.now() }),
    );
  }
}

export function getAttribution(): Attribution {
  const s = readStored();
  return s
    ? { source: s.source, medium: s.medium, campaign: s.campaign, referrer: s.referrer }
    : { source: null, medium: null, campaign: null, referrer: null };
}

function readStored(): Stored | null {
  try {
    const raw = localStorage.getItem(ATTRIBUTION_KEY);
    if (!raw) return null;
    const s = JSON.parse(raw) as Stored;
    return Date.now() - s.savedAt < TTL_MS ? s : null;
  } catch {
    return null;
  }
}

function visitorId(): string {
  let id = localStorage.getItem(VISITOR_KEY);
  if (!id) {
    id = crypto.randomUUID();
    localStorage.setItem(VISITOR_KEY, id);
  }
  return id;
}

/** Sayfa açılışında bir kez çağrılır; sunucu aynı ziyaretçinin 30 dk içindeki tekrarını saymaz. */
export function recordVisit(): void {
  growthApi.visit(visitorId(), location.pathname, getAttribution()).catch(() => {
    /* ölçüm hatası kullanıcıyı etkilememeli */
  });
}
