import { http } from './client';
import type {
  Assignment,
  AuthResponse,
  Contract,
  Listing,
  PendingFirm,
  SendCodeResponse,
  User,
  VerificationPurpose,
} from './types';

const data = <T,>(p: Promise<{ data: T }>) => p.then((r) => r.data);

interface Consents {
  acceptTerms: boolean;
  acceptKvkk: boolean;
}

export const authApi = {
  sendCode: (phoneNumber: string, purpose: VerificationPurpose) =>
    data<SendCodeResponse>(http.post('/auth/phone/send-code', { phoneNumber, purpose })),
  verifyCode: (verificationId: string, code: string) =>
    http.post('/auth/phone/verify', { verificationId, code }),
  registerWorker: (
    body: {
      verificationId: string;
      phoneNumber: string;
      password: string;
      fullName: string;
      nationalId: string;
      birthDate: string;
      city: string;
      iban: string;
    } & Consents,
  ) => data<AuthResponse>(http.post('/auth/register/worker', body)),
  registerFirm: (
    body: {
      verificationId: string;
      phoneNumber: string;
      password: string;
      fullName: string;
      companyName: string;
      taxNumber: string;
      city: string;
    } & Consents,
  ) => data<AuthResponse>(http.post('/auth/register/firm', body)),
  login: (phoneNumber: string, password: string) =>
    data<AuthResponse>(http.post('/auth/login', { phoneNumber, password })),
  logout: () => http.post('/auth/logout'),
  resetPassword: (verificationId: string, phoneNumber: string, newPassword: string) =>
    http.post('/auth/password/reset', { verificationId, phoneNumber, newPassword }),
  me: () => data<User>(http.get('/auth/me')),
};

export interface CreateListingInput {
  title: string;
  description: string;
  category: string;
  city: string | null;
  recipeUrl: string | null;
  imageIds: string[];
  totalQuantity: number;
  unitPrice: number;
  minPerWorker: number;
  maxPerWorker: number;
  deadline: string;
  qualityCriteria: string;
  shippingPayer: 'Firm' | 'Worker';
  acceptanceDays: number;
  publishNow: boolean;
}

export const listingApi = {
  search: (params: { search?: string; category?: string; city?: string }) =>
    data<Listing[]>(http.get('/listings', { params })),
  get: (id: string) => data<Listing>(http.get(`/listings/${id}`)),
  mine: () => data<Listing[]>(http.get('/listings/mine')),
  create: (body: CreateListingInput) => data<{ id: string }>(http.post('/listings', body)),
  publish: (id: string) => http.post(`/listings/${id}/publish`),
  updateImages: (id: string, imageIds: string[]) => http.put(`/listings/${id}/images`, { imageIds }),
  cancel: (id: string) => http.post(`/listings/${id}/cancel`),
  assignments: (id: string) => data<Assignment[]>(http.get(`/listings/${id}/assignments`)),
  apply: (id: string, quantity: number, note: string) =>
    data<{ id: string }>(http.post(`/listings/${id}/apply`, { quantity, note })),
};

export const fileApi = {
  /** Görseli yükler; dönen kimlik ilan kaydedilirken gönderilir. onProgress: 0–1 arası. */
  uploadListingImage: (image: Blob, onProgress?: (ratio: number) => void) => {
    const form = new FormData();
    form.append('file', image, 'image.jpg');
    return data<{ id: string; contentType: string; sizeBytes: number }>(
      http.post('/files/listing-images', form, {
        onUploadProgress: (e) => e.total && onProgress?.(e.loaded / e.total),
      }),
    );
  },
};

export const assignmentApi = {
  mine: () => data<Assignment[]>(http.get('/assignments/mine')),
  get: (id: string) => data<Assignment>(http.get(`/assignments/${id}`)),
  // firma
  requestDemo: (id: string) => http.post(`/assignments/${id}/request-demo`),
  approveDemo: (id: string) => http.post(`/assignments/${id}/approve-demo`),
  rejectDemo: (id: string, reason: string) => http.post(`/assignments/${id}/reject-demo`, { reason }),
  assign: (id: string, quantity: number) => http.post(`/assignments/${id}/assign`, { quantity }),
  fund: (id: string) => http.post(`/assignments/${id}/fund`),
  shipMaterial: (id: string, value: string) => http.post(`/assignments/${id}/ship-material`, { value }),
  review: (id: string, acceptedQuantity: number, note: string) =>
    http.post(`/assignments/${id}/review`, { acceptedQuantity, note }),
  // işçi
  submitDemo: (id: string, value: string) => http.post(`/assignments/${id}/submit-demo`, { value }),
  shipProduct: (id: string, value: string) => http.post(`/assignments/${id}/ship-product`, { value }),
  withdraw: (id: string) => http.post(`/assignments/${id}/withdraw`),
  dispute: (id: string, reason: string) => http.post(`/assignments/${id}/dispute`, { reason }),
  acceptRejection: (id: string) => http.post(`/assignments/${id}/accept-rejection`),
  // ortak
  rate: (id: string, score: number, comment: string) => http.post(`/assignments/${id}/rate`, { score, comment }),
};

/** Java sözleşme servisi */
export const contractApi = {
  byAssignment: (assignmentId: string) => data<Contract>(http.get(`/contracts/by-assignment/${assignmentId}`)),
  requestOtp: (contractId: string) =>
    data<{ expiresAt: string; devCode: string | null }>(http.post(`/contracts/${contractId}/otp`)),
  sign: (contractId: string, code: string) => data<Contract>(http.post(`/contracts/${contractId}/sign`, { code })),
};

export const adminApi = {
  pendingFirms: () => data<PendingFirm[]>(http.get('/admin/firms/pending')),
  approveFirm: (id: string) => http.post(`/admin/firms/${id}/approve`),
  disputes: () => data<Assignment[]>(http.get('/admin/disputes')),
  resolve: (id: string, workerWins: boolean, note: string) =>
    http.post(`/admin/disputes/${id}/resolve`, { workerWins, note }),
};
