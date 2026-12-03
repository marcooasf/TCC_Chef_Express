import { UserRole } from '../auth/auth.models';
import { DayPeriod } from '../professionals/day-periods';

/** Flow agreed in docs/tarefa-12/passo-1-status-e-tabelas.md. */
export type OrderStatus =
  | 'AwaitingProposal'
  | 'ProposalSent'
  | 'AwaitingPayment'
  | 'Confirmed'
  | 'Delivered'
  | 'Completed'
  | 'Declined'
  | 'Cancelled';

export type ServiceType = 'WeeklyMeals' | 'Event';
export type ServiceMode = 'CookOnly' | 'FullService';
export type ProposalStatus = 'Pending' | 'Accepted' | 'Rejected' | 'Closed';

/** What the logged-in user can do right now. The screen shows only these buttons. */
export type OrderAction =
  | 'SendMessage'
  | 'SendProposal'
  | 'Decline'
  | 'AcceptProposal'
  | 'RejectProposal'
  | 'Cancel'
  /** Task 15. */
  | 'Pay'
  /** Task 16. */
  | 'MarkDelivered'
  /** Task 16. */
  | 'Complete'
  /** Task 16: the client rates the completed order. */
  | 'Review';

/** The client's review of a completed order (task 16). */
export interface OrderReview {
  rating: number;
  comment: string | null;
  createdAt: string;
}

/** Body of POST /api/orders. */
export interface CreateOrderRequest {
  /** Profile id (the one of the public profile). */
  professionalId: string;
  /** yyyy-MM-dd */
  date: string;
  period: DayPeriod | null;
  serviceType: ServiceType | null;
  serviceMode: ServiceMode | null;
  guestCount: number | null;
  description: string;
}

/** The price is worked out by the API: hours × hourly rate + ingredients cost. */
export interface SendProposalRequest {
  hours: number | null;
  ingredients: string;
  hourlyRate: number | null;
  /** Only with "Leva tudo" (FullService); null or 0 otherwise. */
  ingredientsCost: number | null;
}

/**
 * A proposal as the viewer sees it: each side sees only their own fee.
 * Client: clientFee and clientTotal. Professional: professionalFee and professionalNet. The rest is null.
 */
export interface Proposal {
  id: string;
  hours: number;
  hourlyRate: number;
  ingredients: string;
  ingredientsCost: number;
  /** hours × hourlyRate + ingredientsCost */
  servicePrice: number;
  clientFee: number | null;
  clientTotal: number | null;
  professionalFee: number | null;
  professionalNet: number | null;
  status: ProposalStatus;
  sentAt: string;
  respondedAt: string | null;
}

export interface Order {
  id: string;
  status: OrderStatus;
  /** Open, but the date has passed: nothing can move forward. */
  isExpired: boolean;
  /** yyyy-MM-dd */
  date: string;
  period: DayPeriod;
  serviceType: ServiceType;
  serviceMode: ServiceMode;
  guestCount: number;
  description: string;
  closeReason: string | null;
  /** The logged-in user's side in this order. */
  viewerRole: UserRole;
  client: { id: string; name: string };
  /** id = profile id; userId = the professional's user (author of their messages). */
  /** hourlyRate: the profile's current rate (the proposal form starts from it). */
  professional: {
    id: string;
    userId: string;
    name: string;
    photoUrl: string | null;
    hourlyRate: number;
  };
  /** Oldest first: the last one is the current (or accepted) proposal. */
  proposals: Proposal[];
  actions: OrderAction[];
  /** When the simulated payment was confirmed (task 15); null while not paid. */
  paidAt: string | null;
  review: OrderReview | null;
  createdAt: string;
  updatedAt: string;
}

/** A line of "Meus pedidos". */
export interface OrderSummary {
  id: string;
  status: OrderStatus;
  isExpired: boolean;
  /** yyyy-MM-dd */
  date: string;
  period: DayPeriod;
  serviceType: ServiceType;
  guestCount: number;
  viewerRole: UserRole;
  counterpartName: string;
  counterpartPhotoUrl: string | null;
  updatedAt: string;
}

export interface OrderMessage {
  id: string;
  authorId: string;
  text: string;
  sentAt: string;
}

/** The fee of the caller's side, for the preview while a proposal is typed. */
export interface ServiceFee {
  side: UserRole;
  /** Fraction: 0.05 = 5%. */
  percent: number;
  minimum: number;
}
