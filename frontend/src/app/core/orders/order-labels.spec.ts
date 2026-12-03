import { feeFor, isEnded, statusLabel } from './order-labels';

describe('Order labels', () => {
  it('previews the fee with the same rule as the API', () => {
    const professional = { side: 'Professional' as const, percent: 0.05, minimum: 5 };

    expect(feeFor(120, professional)).toBe(6);
    expect(feeFor(60, professional)).toBe(5); // the minimum
    expect(feeFor(8000, professional)).toBe(400);
  });

  it('puts finished and expired orders in the ended tab', () => {
    expect(isEnded('ProposalSent', false)).toBe(false);
    expect(isEnded('ProposalSent', true)).toBe(true);
    expect(isEnded('Cancelled', false)).toBe(true);
    expect(statusLabel('ProposalSent', true).label).toBe('A data já passou');
  });
});
