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

/** Medicines are refused: they can be needed, and distributed by health centers, but not donated. */
export const DONATION_CATEGORIES = HELP_CATEGORIES.filter((c) => c !== 'Medicine');

export type SoulInNeedStatus = 'Active' | 'Expired' | 'Closed' | 'Gone';
export type NeedStatus = 'Open' | 'TakenCharge' | 'Fulfilled' | 'Cancelled';
export type OfferStatus = 'Available' | 'Reserved' | 'InStock' | 'Distributed' | 'Withdrawn' | 'Lost';

export const OFFER_LOSS_REASONS = ['Expired', 'Damaged', 'Missing', 'Other'] as const;
export type OfferLossReason = (typeof OFFER_LOSS_REASONS)[number];

export const ABUSE_REASONS = ['Resale', 'FakeDistribution', 'Behaviour', 'Other'] as const;
export type AbuseReason = (typeof ABUSE_REASONS)[number];
export type AbuseReportStatus = 'Pending' | 'Upheld' | 'Dismissed';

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
  /** The reservation is released afterwards if the offer has not been collected. */
  reservedUntil: string | null;
  createdAt: string;
  updatedAt: string;
  /** Only for the intermediary who reserved it, who gives it to the holder when receiving the offer. */
  handoverCode: string | null;
  /** When its current holder received it (null while the donor holds it). */
  receivedAt: string | null;
  /** When its holder is reminded to tell what became of it. */
  newsExpectedAt: string | null;
  distanceInMeters: number | null;
  distributedToSoulInNeedId: number | null;
  distributedAtPointId: number | null;
  distributedAt: string | null;
  lossReason: OfferLossReason | null;
  lossNote: string | null;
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
  /** Null for an individual. */
  registrationNumber: string | null;
  motivation: string;
  status: IntermediaryApplicationStatus;
  submittedAt: string;
  reviewedByName: string | null;
  reviewedAt: string | null;
  reviewNote: string | null;
  /** Other people who applied with the same number (only filled for the administrators). */
  sameNumberApplicants: string[];
}

/** What an intermediary did with the donations of others, and how many it can have in its hands. */
export interface IntermediaryStanding {
  userId: string;
  name: string;
  inHands: number;
  distributed: number;
  lost: number;
  allowance: number;
  /** Set by an administrator, null when the allowance is progressive. */
  customAllowance: number | null;
  /** Required to reserve donations. */
  charterAcceptedAt: string | null;
  isSuspended: boolean;
  suspendedAt: string | null;
  suspensionReason: string | null;
}

export type IntermediaryAlert =
  | 'DormantStock'
  | 'ManyLosses'
  | 'SelfReportedSouls'
  | 'AbuseReports';

/** An intermediary as seen by the administrators. */
export interface IntermediaryOverview extends Omit<IntermediaryStanding, 'charterAcceptedAt'> {
  /** In its hands for too long. */
  dormant: number;
  /** Distributed to people it reported itself. */
  toSelfReportedSouls: number;
  /** Not dismissed. */
  abuseReports: number;
  alerts: IntermediaryAlert[];
}

/** About either an offer or a distribution point. */
export interface ReportAbuse {
  offerId?: number;
  distributionPointId?: number;
  reason: AbuseReason;
  description: string;
}

export interface AbuseReport {
  id: number;
  reporterName: string;
  subjectName: string;
  offerId: number | null;
  distributionPointId: number | null;
  reason: AbuseReason;
  description: string;
  status: AbuseReportStatus;
  reportedAt: string;
  reviewedByName: string | null;
  reviewNote: string | null;
}

export interface ImpactStats {
  soulsHelped: number;
  needsFulfilled: number;
  offersDistributed: number;
  activeDistributionPoints: number;
}
