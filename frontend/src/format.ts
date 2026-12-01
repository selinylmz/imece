import type { AssignmentStatus } from './api/types';
import { locale } from './i18n';

// Para ve tarih biçimleri etkin dilin yerel ayarını kullanır (tr → 1.980,00 ₺, 14 Aralık 2026).
export const formatMoney = (v: number) =>
  new Intl.NumberFormat(locale(), { style: 'currency', currency: 'TRY', currencyDisplay: 'narrowSymbol' }).format(v);
export const formatDate = (v: string) =>
  new Intl.DateTimeFormat(locale(), { day: '2-digit', month: 'long', year: 'numeric' }).format(new Date(v));
export const formatDateTime = (v: string) =>
  new Intl.DateTimeFormat(locale(), { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(v));
export const formatNumber = (v: number) => v.toLocaleString(locale());

// Durum etiketleri dil dosyasındadır: status.assignment.*, status.listing.*, status.lead.*
export const assignmentStatusTone = (s: AssignmentStatus): 'neutral' | 'info' | 'good' | 'warn' | 'bad' => {
  switch (s) {
    case 'Paid':
    case 'Accepted':
      return 'good';
    case 'Rejected':
    case 'Disputed':
      return 'warn';
    case 'Refunded':
    case 'Closed':
    case 'Applied':
      return 'neutral';
    default:
      return 'info';
  }
};
