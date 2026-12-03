import { OrderStatus, ServiceFee, ServiceMode, ServiceType } from './orders.models';

/** How a status looks: the text and the colour group of the status chip. */
export interface StatusLabel {
  label: string;
  icon: string;
  /** waiting: someone has to act; done: went well; closed: ended without a service. */
  tone: 'waiting' | 'confirmed' | 'done' | 'closed';
}

export const ORDER_STATUS: Record<OrderStatus, StatusLabel> = {
  AwaitingProposal: { label: 'Aguardando proposta', icon: 'hourglass_top', tone: 'waiting' },
  ProposalSent: { label: 'Proposta enviada', icon: 'request_quote', tone: 'waiting' },
  AwaitingPayment: { label: 'Aguardando pagamento', icon: 'payments', tone: 'waiting' },
  Confirmed: { label: 'Confirmado', icon: 'event_available', tone: 'confirmed' },
  Delivered: { label: 'Realizado, aguardando o cliente', icon: 'task_alt', tone: 'confirmed' },
  Completed: { label: 'Concluído', icon: 'verified', tone: 'done' },
  Declined: { label: 'Recusado pelo profissional', icon: 'block', tone: 'closed' },
  Cancelled: { label: 'Cancelado', icon: 'cancel', tone: 'closed' },
};

/** Open order whose date has passed (decision of task 12): shown as ended. */
export const EXPIRED_STATUS: StatusLabel = {
  label: 'A data já passou',
  icon: 'event_busy',
  tone: 'closed',
};

export function statusLabel(status: OrderStatus, isExpired: boolean): StatusLabel {
  return isExpired ? EXPIRED_STATUS : ORDER_STATUS[status];
}

/** Ended orders go to the "Encerrados" tab. */
export function isEnded(status: OrderStatus, isExpired: boolean): boolean {
  return isExpired || status === 'Completed' || status === 'Declined' || status === 'Cancelled';
}

export const SERVICE_TYPES: readonly {
  value: ServiceType;
  label: string;
  icon: string;
  hint: string;
}[] = [
  {
    value: 'WeeklyMeals',
    label: 'Marmitas da semana',
    icon: 'lunch_dining',
    hint: 'Refeições prontas pra semana',
  },
  {
    value: 'Event',
    label: 'Festa ou evento',
    icon: 'celebration',
    hint: 'Jantar, aniversário, casamento',
  },
];

export const SERVICE_MODES: readonly { value: ServiceMode; label: string; hint: string }[] = [
  { value: 'CookOnly', label: 'Só cozinha', hint: 'Você fornece os ingredientes e os utensílios' },
  {
    value: 'FullService',
    label: 'Leva tudo',
    hint: 'O profissional traz ingredientes e utensílios',
  },
];

export function serviceTypeLabel(value: ServiceType): string {
  return SERVICE_TYPES.find((t) => t.value === value)!.label;
}

export function serviceModeLabel(value: ServiceMode): string {
  return SERVICE_MODES.find((m) => m.value === value)!.label;
}

/** Same rule as the API (ServiceFeeRule): max(minimum, percent x price), cents rounded half up. Preview only. */
export function feeFor(price: number, fee: ServiceFee): number {
  return Math.max(fee.minimum, Math.round(price * fee.percent * 100) / 100);
}
