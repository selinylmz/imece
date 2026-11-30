import type { AssignmentStatus, ListingStatus } from './api/types';

const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });
const date = new Intl.DateTimeFormat('tr-TR', { day: '2-digit', month: 'long', year: 'numeric' });
const dateTime = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'medium', timeStyle: 'short' });

export const formatMoney = (v: number) => money.format(v);
export const formatDate = (v: string) => date.format(new Date(v));
export const formatDateTime = (v: string) => dateTime.format(new Date(v));

export const assignmentStatusLabel: Record<AssignmentStatus, string> = {
  Applied: 'Başvuru',
  DemoRequested: 'Demo bekleniyor',
  DemoApproved: 'Demo onaylı',
  QuantityAssigned: 'Adet atandı · imza bekleniyor',
  ContractSigned: 'Sözleşme imzalandı',
  Funded: 'Ödeme bloke edildi',
  InProduction: 'Üretimde',
  Shipped: 'Kargoda',
  Accepted: 'Kabul edildi',
  Paid: 'Ödendi',
  Rejected: 'Reddedildi',
  Disputed: 'Uyuşmazlık',
  Refunded: 'İade edildi',
  Closed: 'Kapandı',
};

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
      return 'neutral';
    case 'Applied':
      return 'neutral';
    default:
      return 'info';
  }
};

export const listingStatusLabel: Record<ListingStatus, string> = {
  Draft: 'Taslak',
  Published: 'Yayında',
  Full: 'Adet doldu',
  Completed: 'Tamamlandı',
  Cancelled: 'İptal',
};
