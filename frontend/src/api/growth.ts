import { http } from './client';

export interface Attribution {
  source: string | null;
  medium: string | null;
  campaign: string | null;
  referrer: string | null;
}

export interface PlatformConfig {
  preLaunch: boolean;
  /** Kullanıcı SMS kodunu gerçekten alabiliyor mu? Değilse doğrulama adımları gösterilmez. */
  smsEnabled: boolean;
  categories: string[];
}

export interface JoinWaitlistResponse {
  entryId: string;
  alreadyJoined: boolean;
  phoneVerified: boolean;
}

export interface GrowthSummary {
  preLaunch: boolean;
  visitors: number;
  waitlistTotal: number;
  waitlistVerified: number;
  weeklyHoursTotal: number;
  leadsTotal: number;
  leadsInProgress: number;
  leadsCompleted: number;
  leadQuantityTotal: number;
  leadValueTotal: number;
  sources: { source: string; visitors: number; waitlist: number; verified: number; leads: number }[];
  cities: { name: string; count: number }[];
  categories: { name: string; count: number }[];
  daily: { date: string; visitors: number; waitlist: number; leads: number }[];
}

export interface WaitlistRow {
  id: string;
  fullName: string;
  phoneNumber: string;
  city: string;
  categories: string;
  weeklyHours: number;
  phoneVerified: boolean;
  source: string | null;
  campaign: string | null;
  createdAt: string;
}

export type LeadStatus = 'New' | 'Contacted' | 'Matched' | 'Completed' | 'Lost';

export interface FirmLeadRow {
  id: string;
  companyName: string;
  contactName: string;
  phoneNumber: string;
  city: string;
  category: string;
  productDescription: string;
  quantity: number;
  targetUnitPrice: number | null;
  estimatedValue: number | null;
  neededBy: string | null;
  notes: string | null;
  status: LeadStatus;
  adminNote: string | null;
  source: string | null;
  campaign: string | null;
  createdAt: string;
}

const data = <T,>(p: Promise<{ data: T }>) => p.then((r) => r.data);

export const growthApi = {
  config: () => data<PlatformConfig>(http.get('/platform/config')),
  visit: (visitorId: string, path: string, attribution: Attribution) =>
    http.post('/platform/visit', { visitorId, path, attribution }),
  joinWaitlist: (body: {
    fullName: string;
    phoneNumber: string;
    city: string;
    categories: string[];
    weeklyHours: number;
    interestedListingId: string | null;
    acceptKvkk: boolean;
    attribution: Attribution;
  }) => data<JoinWaitlistResponse>(http.post('/waitlist', body)),
  confirmWaitlistPhone: (entryId: string, verificationId: string) =>
    http.post(`/waitlist/${entryId}/confirm-phone`, { verificationId }),
  submitLead: (body: {
    companyName: string;
    contactName: string;
    phoneNumber: string;
    city: string;
    category: string;
    productDescription: string;
    quantity: number;
    targetUnitPrice: number | null;
    neededBy: string | null;
    notes: string | null;
    acceptKvkk: boolean;
    attribution: Attribution;
  }) => data<{ id: string }>(http.post('/firm-leads', body)),
  // yönetim
  summary: () => data<GrowthSummary>(http.get('/admin/growth/summary')),
  waitlist: () => data<WaitlistRow[]>(http.get('/admin/growth/waitlist')),
  leads: () => data<FirmLeadRow[]>(http.get('/admin/growth/leads')),
  setLeadStatus: (id: string, status: LeadStatus, note: string) =>
    http.post(`/admin/growth/leads/${id}/status`, { status, note }),
};
