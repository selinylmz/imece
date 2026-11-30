import axios, { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import type { AuthResponse } from './types';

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

interface ProblemDetails {
  title?: string;
  errors?: Record<string, string[]>;
}

/** .NET ve Java servisleri aynı ProblemDetails (RFC 7807) biçimini döner. */
export function errorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const problem = error.response?.data as ProblemDetails | undefined;
    if (problem?.errors) return Object.values(problem.errors).flat().join(' ');
    if (problem?.title) return problem.title;
    if (!error.response) return 'Sunucuya ulaşılamadı. İnternet bağlantınızı kontrol edin.';
  }
  return 'Beklenmeyen bir hata oluştu.';
}
