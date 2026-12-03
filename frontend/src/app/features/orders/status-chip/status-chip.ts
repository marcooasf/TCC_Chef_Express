import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { statusLabel } from '../../../core/orders/order-labels';
import { OrderStatus } from '../../../core/orders/orders.models';

/** The order status as a small coloured label (text and icon, never colour alone). */
@Component({
  selector: 'app-status-chip',
  imports: [MatIconModule],
  host: { '[class]': 'label().tone' },
  template: `<mat-icon aria-hidden="true">{{ label().icon }}</mat-icon
    >{{ label().label }}`,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 4px;
      padding: 2px var(--space-2);
      border: 1.5px solid currentColor;
      border-radius: var(--radius-sm);
      font: var(--mat-sys-label-medium);
      font-weight: 600;
      white-space: nowrap;
    }
    :host(.waiting) {
      background: var(--mat-sys-tertiary-container);
      color: var(--mat-sys-on-tertiary-container);
    }
    :host(.confirmed) {
      background: var(--mat-sys-primary-container);
      color: var(--mat-sys-on-primary-container);
    }
    :host(.done) {
      background: var(--mat-sys-secondary-container);
      color: var(--mat-sys-on-secondary-container);
    }
    :host(.closed) {
      background: var(--mat-sys-surface-container-high);
      color: var(--mat-sys-on-surface-variant);
    }
    mat-icon {
      font-size: 16px;
      width: 16px;
      height: 16px;
    }
  `,
})
export class StatusChip {
  readonly status = input.required<OrderStatus>();
  readonly expired = input(false);

  protected readonly label = computed(() => statusLabel(this.status(), this.expired()));
}
