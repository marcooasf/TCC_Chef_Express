import { Component, computed, input, linkedSignal } from '@angular/core';
import { initials } from '../initials/initials';

/**
 * Profile picture with the initials as fallback (no photo, or the file failed to load).
 * Size, border and colours come from the parent's class on <app-avatar> (e.g. `.avatar`).
 * Decorative: the name is always written next to it, so it is hidden from screen readers.
 */
@Component({
  selector: 'app-avatar',
  host: { 'aria-hidden': 'true' },
  template: `
    @if (photoUrl() && !failed()) {
      <img [src]="photoUrl()" alt="" loading="lazy" decoding="async" (error)="failed.set(true)" />
    } @else {
      {{ initials() }}
    }
  `,
  styles: `
    :host {
      overflow: hidden;
    }
    img {
      display: block;
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
  `,
})
export class Avatar {
  readonly name = input.required<string>();
  readonly photoUrl = input<string | null | undefined>(null);

  protected readonly initials = computed(() => initials(this.name()));
  /** Resets whenever the photo changes. */
  protected readonly failed = linkedSignal({ source: this.photoUrl, computation: () => false });
}
