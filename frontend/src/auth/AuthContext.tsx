import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';
import { useNavigate } from 'react-router-dom';
import { useQueryClient } from '@tanstack/react-query';
import { refreshSession, setAccessToken, setSessionExpiredHandler } from '../api/client';
import { authApi } from '../api/endpoints';
import type { AuthResponse, User } from '../api/types';

interface AuthState {
  user: User | null;
  /** Açılışta oturum geri yüklenirken true. Bu sırada korumalı sayfalar login'e yönlendirmez. */
  loading: boolean;
  signIn: (response: AuthResponse) => void;
  signOut: () => Promise<void>;
}

const AuthContext = createContext<AuthState | undefined>(undefined);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);
  const navigate = useNavigate();
  const queryClient = useQueryClient();

  // Sayfa açılınca: httpOnly çerezdeki refresh token ile sessizce oturumu geri getir.
  useEffect(() => {
    refreshSession()
      .then((token) => (token ? authApi.me().then(setUser) : setUser(null)))
      .catch(() => setUser(null))
      .finally(() => setLoading(false));
  }, []);

  // Oturum sunucu tarafında sona erdiyse (yenileme başarısız) kullanıcıyı girişe gönder.
  useEffect(() => {
    setSessionExpiredHandler(() => {
      setUser(null);
      queryClient.clear();
      navigate('/giris', { replace: true, state: { expired: true } });
    });
  }, [navigate, queryClient]);

  const signIn = useCallback((response: AuthResponse) => {
    setAccessToken(response.accessToken);
    setUser(response.user);
  }, []);

  const signOut = useCallback(async () => {
    try {
      await authApi.logout(); // sunucudaki refresh token iptal edilir ve çerez silinir
    } finally {
      setAccessToken(null);
      setUser(null);
      queryClient.clear(); // önceki kullanıcının verisi önbellekte kalmasın
    }
  }, [queryClient]);

  const value = useMemo(() => ({ user, loading, signIn, signOut }), [user, loading, signIn, signOut]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
