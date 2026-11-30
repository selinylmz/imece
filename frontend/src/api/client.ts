import axios, { AxiosError } from 'axios';

export const TOKEN_KEY = 'imece.token';

/** Her iki backend de aynı origin üzerinden (/api) erişilir; yönlendirmeyi Vite proxy veya nginx yapar. */
export const http = axios.create({ baseURL: '/api' });

http.interceptors.request.use((config) => {
  const token = localStorage.getItem(TOKEN_KEY);
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

http.interceptors.response.use(
  (r) => r,
  (error: AxiosError) => {
    if (error.response?.status === 401) {
      localStorage.removeItem(TOKEN_KEY);
      if (!location.pathname.startsWith('/giris')) location.assign('/giris');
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
    if (!error.response) return 'Sunucuya ulaşılamadı.';
  }
  return 'Beklenmeyen bir hata oluştu.';
}
