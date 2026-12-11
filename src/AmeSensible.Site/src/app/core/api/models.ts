export const HELP_CATEGORIES = [
  'Food',
  'Clothing',
  'Hygiene',
  'Book',
  'Medicine',
  'Blanket',
  'Shelter',
  'Skill',
  'Other',
] as const;
export type HelpCategory = (typeof HELP_CATEGORIES)[number];

export type SoulInNeedStatus = 'Active' | 'Expired' | 'Closed' | 'Gone';
export type NeedStatus = 'Open' | 'TakenCharge' | 'Fulfilled' | 'Cancelled';
export type OfferStatus = 'Available' | 'Reserved' | 'InStock' | 'Distributed' | 'Withdrawn';

export const DISTRIBUTION_POINT_TYPES = [
  'FoodBank',
  'SoupKitchen',
  'SolidarityFridge',
  'VendingMachine',
  'Shelter',
  'ClothingBank',
  'HealthCenter',
  'Other',
] as const;
export type DistributionPointType = (typeof DISTRIBUTION_POINT_TYPES)[number];

export const INTERMEDIARY_KINDS = ['Individual', 'Company', 'Association'] as const;
export type IntermediaryKind = (typeof INTERMEDIARY_KINDS)[number];
export type IntermediaryApplicationStatus = 'Pending' | 'Approved' | 'Rejected';

export interface NearbySearch {
  latitude: number;
  longitude: number;
  distanceInMeters: number;
  category?: HelpCategory | null;
}

export interface Need {
  id: number;
  category: HelpCategory;
  description: string | null;
  isUrgent: boolean;
  status: NeedStatus;
  createdAt: string;
  takenChargeBy: string | null;
  takenChargeByMe: boolean;
  /** End of the commitment of the helper (the need is open again afterwards). */
  takenChargeUntil: string | null;
  fulfilledAt: string | null;
  fulfilledWithOfferId: number | null;
}

export interface SoulInNeed {
  id: number;
  latitude: number;
  longitude: number;
  isExactPosition: boolean;
  description: string | null;
  status: SoulInNeedStatus;
  reportedAt: string;
  lastActivityAt: string;
  expiresAt: string;
  reportedByMe: boolean;
  distanceInMeters: number | null;
  hasUrgentNeed: boolean;
  /** Sensitive Souls who did not find the person since the last confirmed presence. */
  absenceReportsCount: number;
  absenceReportedByMe: boolean;
  needs: Need[];
}

export interface NeedInput {
  category: HelpCategory;
  description: string | null;
  isUrgent: boolean;
}

export interface ReportSoulInNeed {
  latitude: number;
  longitude: number;
  description: string | null;
  needs: NeedInput[];
  confirmNew: boolean;
}

export interface ReportSoulInNeedResult {
  created: boolean;
  soulsInNeed: SoulInNeed[];
}

export interface OfferHandover {
  from: string;
  to: string;
  at: string;
}

export interface Offer {
  id: number;
  category: HelpCategory;
  title: string;
  description: string | null;
  status: OfferStatus;
  latitude: number | null;
  longitude: number | null;
  isExactPosition: boolean;
  donorName: string;
  donatedByMe: boolean;
  holderName: string;
  heldByMe: boolean;
  reservedByName: string | null;
  reservedByMe: boolean;
  createdAt: string;
  updatedAt: string;
  distanceInMeters: number | null;
  distributedToSoulInNeedId: number | null;
  distributedAt: string | null;
  handovers: OfferHandover[];
}

export interface PublishOffer {
  category: HelpCategory;
  title: string;
  description: string | null;
  latitude: number;
  longitude: number;
}

export interface DistributionPoint {
  id: number;
  name: string;
  type: DistributionPointType;
  address: string;
  latitude: number;
  longitude: number;
  openingHours: string | null;
  contact: string | null;
  description: string | null;
  categories: HelpCategory[];
  isActive: boolean;
  managedByMe: boolean;
  distanceInMeters: number | null;
}

export type DistributionPointInput = Omit<DistributionPoint, 'id' | 'isActive' | 'managedByMe' | 'distanceInMeters'>;

export interface IntermediaryApplication {
  id: number;
  applicantName: string;
  kind: IntermediaryKind;
  organizationName: string;
  motivation: string;
  status: IntermediaryApplicationStatus;
  submittedAt: string;
  reviewedByName: string | null;
  reviewedAt: string | null;
  reviewNote: string | null;
}

export interface ImpactStats {
  soulsHelped: number;
  needsFulfilled: number;
  offersDistributed: number;
  activeDistributionPoints: number;
}
