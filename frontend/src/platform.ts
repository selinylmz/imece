import { useQuery } from '@tanstack/react-query';
import { growthApi } from './api/growth';

const fallbackCategories = ['Örgü', 'Paketleme', 'Organizasyon', 'Tekstil', 'Montaj', 'El sanatı'];

/** Sunucudaki platform ayarı. Ön kayıt modu açıkken arayüz "talep ölçme" moduna geçer. */
export function usePlatform() {
  const q = useQuery({ queryKey: ['platform-config'], queryFn: growthApi.config, staleTime: Infinity });
  return {
    loading: q.isPending,
    preLaunch: q.data?.preLaunch ?? false,
    smsEnabled: q.data?.smsEnabled ?? false,
    categories: q.data?.categories ?? fallbackCategories,
  };
}
