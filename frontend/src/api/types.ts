export type Role = 'Worker' | 'Firm' | 'Admin';

export interface User {
  id: string;
  role: Role;
  fullName: string;
  displayName: string;
  phoneNumber: string;
  city: string | null;
  isApproved: boolean;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export type VerificationPurpose = 'Registration' | 'PasswordReset' | 'Waitlist';

export interface SendCodeResponse {
  verificationId: string;
  maskedPhone: string;
  expiresAt: string;
  resendAfterSeconds: number;
  /** Yalnızca geliştirme ortamında dolu gelir (SMS sağlayıcısı yok). */
  devCode: string | null;
}

export type ListingStatus = 'Draft' | 'Published' | 'Full' | 'Completed' | 'Cancelled';

export interface Listing {
  id: string;
  firmId: string;
  firmName: string;
  firmRating: number | null;
  title: string;
  description: string;
  category: string;
  city: string | null;
  recipeUrl: string | null;
  /** Görsel kimlikleri; ilki kapak. Adres için images.ts → imageUrl(id) */
  imageIds: string[];
  /** Kaynak gösterilmesi gereken (serbest lisanslı) görseller: görsel kimliği → fotoğrafçı ve lisans. */
  imageCredits?: Record<string, { credit: string; sourceUrl: string | null }>;
  totalQuantity: number;
  assignedQuantity: number;
  remainingQuantity: number;
  unitPrice: number;
  minPerWorker: number;
  maxPerWorker: number;
  deadline: string;
  qualityCriteria: string;
  shippingPayer: 'Firm' | 'Worker';
  acceptanceDays: number;
  status: ListingStatus;
  createdAt: string;
}

export type AssignmentStatus =
  | 'Applied'
  | 'DemoRequested'
  | 'DemoApproved'
  | 'QuantityAssigned'
  | 'ContractSigned'
  | 'Funded'
  | 'InProduction'
  | 'Shipped'
  | 'Accepted'
  | 'Paid'
  | 'Rejected'
  | 'Disputed'
  | 'Refunded'
  | 'Closed';

export interface PaymentSummary {
  totalCharged: number;
  grossAmount: number;
  commissionAmount: number;
  releasedToWorker: number;
  refundedToFirm: number;
  status: string;
}

export interface Assignment {
  id: string;
  listingId: string;
  listingTitle: string;
  firmId: string;
  firmName: string;
  workerId: string;
  workerName: string;
  workerRating: number | null;
  status: AssignmentStatus;
  requestedQuantity: number;
  assignedQuantity: number;
  acceptedQuantity: number;
  unitPrice: number;
  deadline: string;
  acceptanceDays: number;
  workerNote: string | null;
  demoReference: string | null;
  demoSubmittedAt: string | null;
  contractId: string | null;
  materialTrackingCode: string | null;
  productTrackingCode: string | null;
  shippedAt: string | null;
  reviewNote: string | null;
  disputeReason: string | null;
  resolutionNote: string | null;
  isLate: boolean;
  canRate: boolean;
  createdAt: string;
  payment: PaymentSummary | null;
}

export interface Contract {
  id: string;
  assignmentId: string;
  status: 'PENDING_SIGNATURES' | 'SIGNED';
  templateVersion: string;
  content: string;
  contentHash: string;
  createdAt: string;
  firmSignedAt: string | null;
  workerSignedAt: string | null;
  myParty: 'FIRM' | 'WORKER';
  iHaveSigned: boolean;
}

export interface PendingFirm {
  id: string;
  companyName: string;
  fullName: string;
  taxNumber: string;
  phoneNumber: string;
  city: string | null;
  createdAt: string;
}
