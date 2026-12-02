import { Directive, ElementRef, forwardRef, inject, input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

/** Up to R$ 99.999.999,99: matches the API's decimal(10,2) columns. */
const DEFAULT_MAX_DIGITS = 10;

const formatter = new Intl.NumberFormat('pt-BR', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
});

/** Formats a value in reais as "1.250,50" (no currency symbol: put "R$" in a matTextPrefix). */
export function formatMoney(value: number | null | undefined): string {
  return value == null || Number.isNaN(value) ? '' : formatter.format(value);
}

/** Reads the digits typed so far as cents ("1.250,5" → 12505 → 125.05). Null when there are none. */
export function parseMoneyDigits(text: string, maxDigits = DEFAULT_MAX_DIGITS): number | null {
  const digits = text
    .replace(/\D/g, '')
    .replace(/^0+(?=\d)/, '')
    .slice(0, maxDigits);
  return digits ? Number(digits) / 100 : null;
}

/**
 * Money field typed like a banking app: digits fill in from the right
 * (1 → 0,01, 15 → 0,15, 15050 → 150,50). The form control holds a number in reais, or null.
 *
 *   <span matTextPrefix>R$&nbsp;</span>
 *   <input matInput appMoneyInput formControlName="price" />
 */
@Directive({
  selector: 'input[appMoneyInput]',
  providers: [
    { provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => MoneyInput), multi: true },
  ],
  host: {
    type: 'text',
    inputmode: 'numeric',
    autocomplete: 'off',
    class: 'numeric',
    '(input)': 'onInput()',
    '(blur)': 'onTouched()',
  },
})
export class MoneyInput implements ControlValueAccessor {
  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;

  /** Maximum number of digits, cents included. */
  readonly maxDigits = input(DEFAULT_MAX_DIGITS);

  private onChange: (value: number | null) => void = () => {};
  protected onTouched: () => void = () => {};

  writeValue(value: number | null | undefined): void {
    this.element.value = formatMoney(value);
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.element.disabled = disabled;
  }

  protected onInput(): void {
    const value = parseMoneyDigits(this.element.value, this.maxDigits());
    this.element.value = formatMoney(value);
    // Digits grow from the right, so the caret belongs at the end.
    const end = this.element.value.length;
    this.element.setSelectionRange(end, end);
    this.onChange(value);
  }
}
