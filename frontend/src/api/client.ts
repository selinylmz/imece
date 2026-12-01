import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import type { AuthResponse } from './types';
import i18n from '../i18n';

/**
 * Oturum modeli
 * - Access token (15 dk) SADECE bellekte (bu değişkende) tutulur. localStorage'a yazılmaz, çünkü
 *   sayfaya sızan bir script localStorage'ı okuyabilir.
 * - Refresh token httpOnly bir çerezde durur; JavaScript onu hiç göremez, tarayıcı /api/auth/* isteklerine kendisi ekler.
 * - Sayfa yenilenince bellek sıfırlanır; AuthContext açılışta /auth/refresh çağırarak oturumu geri getirir.
 */
let accessToken: string | null = null;
let onSessionExpired: (() => void) | null = null;

export function setAccessToken(token: string | null) {
  accessToken = token;
}

export function setSessionExpiredHandler(handler: () => void) {
  onSessionExpired = handler;
}

/** Her iki backend de aynı origin üzerinden (/api) erişilir; yönlendirmeyi Vite proxy veya nginx yapar. */
export const http = axios.create({ baseURL: '/api' });

http.interceptors.request.use((config) => {
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;
  config.headers['Accept-Language'] = i18n.language; // sunucu ileride yerelleştirilmiş içerik döndürebilsin
  return config;
});

/**
 * Aynı anda 5 istek 401 alırsa 5 kez yenileme yapılmasın: tek bir yenileme isteği paylaşılır (single-flight).
 */
let refreshing: Promise<string | null> | null = null;

export function refreshSession(): Promise<string | null> {
  refreshing ??= axios
    .post<AuthResponse>('/api/auth/refresh')
    .then((r) => {
      setAccessToken(r.data.accessToken);
      return r.data.accessToken;
    })
    .catch(() => {
      setAccessToken(null);
      return null;
    })
    .finally(() => {
      refreshing = null;
    });
  return refreshing;
}

type RetriableConfig = InternalAxiosRequestConfig & { _retried?: boolean };

http.interceptors.response.use(
  (r) => r,
  async (error: AxiosError) => {
    const config = error.config as RetriableConfig | undefined;
    const isAuthCall = config?.url?.startsWith('/auth/');

    // Access token'ın süresi dolduysa kullanıcıyı login'e atmak yerine sessizce yenileyip isteği tekrarla.
    if (error.response?.status === 401 && config && !config._retried && !isAuthCall) {
      config._retried = true;
      const token = await refreshSession();
      if (token) {
        config.headers.Authorization = `Bearer ${token}`;
        return http(config);
      }
      onSessionExpired?.();
    }
    return Promise.reject(error);
  },
);

type Args = Record<string, unknown>;

interface ValidationDetail {
  field: string;
  code: string;
  args?: Args | null;
}

interface ProblemDetails {
  title?: string;
  code?: string;
  args?: Args;
  errors?: Record<string, string[]>;
  details?: ValidationDetail[];
}

/** Kodun seçili dildeki karşılığı; dil dosyasında yoksa undefined (o zaman sunucunun Türkçe mesajı gösterilir). */
function translateCode(code: string | undefined, args: Args = {}): string | undefined {
  if (!code) return undefined;
  const key = `errors.codes.${code}`;
  return i18n.exists(key) ? i18n.t(key, args) : undefined;
}

/**
 * Form doğrulama hatası: önce özel kod (örn. validation.phone), yoksa kuralın genel çevirisi
 * (örn. NotEmptyValidator → "{{field}} boş olamaz") ve alanın seçili dildeki adı.
 */
function translateValidation(d: ValidationDetail, fallback?: string): string | undefined {
  const args = { ...(d.args ?? {}) };
  const specific = translateCode(d.code, args);
  if (specific) return specific;
  const generic = `errors.validation.${d.code}`;
  if (i18n.exists(generic)) {
    const field = i18n.t(`errors.fields.${d.field}`, { defaultValue: d.field });
    return i18n.t(generic, { ...args, field });
  }
  return fallback;
}

/**
 * .NET ve Java servisleri aynı ProblemDetails (RFC 7807) biçimini döner ve her hatayla bir kod gönderir.
 * Kullanıcıya gösterilen metin bu koda göre seçili dilin dosyasından alınır.
 */
export function errorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const problem = error.response?.data as ProblemDetails | undefined;
    if (problem?.details?.length) {
      return problem.details
        .map((d) => translateValidation(d, problem.errors?.[d.field]?.[0]))
        .filter((m, i, all) => m && all.indexOf(m) === i)
        .join(' ');
    }
    const translated = translateCode(problem?.code, problem?.args);
    if (translated) return translated;
    if (problem?.errors) return Object.values(problem.errors).flat().join(' ');
    if (problem?.title) return problem.title;
    if (!error.response) return i18n.t('errors.network');
  }
  return i18n.t('errors.unexpected');
}
