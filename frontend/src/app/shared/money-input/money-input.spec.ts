import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { formatMoney, MoneyInput, parseMoneyDigits } from './money-input';

@Component({
  imports: [ReactiveFormsModule, MoneyInput],
  template: `<input appMoneyInput [formControl]="price" />`,
})
class Host {
  readonly price = new FormControl<number | null>(null);
}

function type(input: HTMLInputElement, text: string) {
  input.value = text;
  input.dispatchEvent(new Event('input'));
}

describe('MoneyInput', () => {
  it('formats in pt-BR with cents', () => {
    expect(formatMoney(1250.5)).toBe('1.250,50');
    expect(formatMoney(0)).toBe('0,00');
    expect(formatMoney(null)).toBe('');
  });

  it('reads digits as cents', () => {
    expect(parseMoneyDigits('1')).toBe(0.01);
    expect(parseMoneyDigits('15050')).toBe(150.5);
    expect(parseMoneyDigits('1.250,50')).toBe(1250.5);
    expect(parseMoneyDigits('R$ abc')).toBeNull();
    expect(parseMoneyDigits('123456789012')).toBe(12345678.9); // capped at 10 digits
  });

  it('fills from the right as the user types and updates the control', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;

    type(input, '15050');
    expect(input.value).toBe('150,50');
    expect(fixture.componentInstance.price.value).toBe(150.5);

    type(input, '150,5'); // backspace removes the last digit
    expect(input.value).toBe('15,05');
    expect(fixture.componentInstance.price.value).toBe(15.05);

    type(input, '');
    expect(fixture.componentInstance.price.value).toBeNull();
  });

  it('shows values set from code and blocks non-numeric input', async () => {
    const fixture = TestBed.createComponent(Host);
    fixture.componentInstance.price.setValue(1250);
    await fixture.whenStable();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    expect(input.value).toBe('1.250,00');
    expect(input.getAttribute('inputmode')).toBe('numeric');

    type(input, '1.250,00e');
    expect(input.value).toBe('1.250,00');
  });
});
