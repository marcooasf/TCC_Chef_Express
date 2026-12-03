import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { provideBrazilianLocale } from '../../../core/locale/locale.providers';
import { OrderSummary } from '../../../core/orders/orders.models';
import { MyOrders } from './my-orders';

const order = (id: string, status: OrderSummary['status'], isExpired = false): OrderSummary => ({
  id,
  status,
  isExpired,
  date: '2026-12-10',
  period: 'Evening',
  serviceType: 'Event',
  guestCount: 20,
  viewerRole: 'Client',
  counterpartName: `Chef ${id}`,
  counterpartPhotoUrl: null,
  updatedAt: '2026-12-03T12:00:00Z',
});

async function setup(orders: OrderSummary[]) {
  TestBed.configureTestingModule({
    imports: [MyOrders],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideBrazilianLocale(),
      { provide: AuthService, useValue: { user: signal({ id: 'u1', role: 'Client' }) } },
    ],
  });
  const fixture = TestBed.createComponent(MyOrders);
  fixture.detectChanges();
  TestBed.inject(HttpTestingController).expectOne('/api/orders').flush(orders);
  await fixture.whenStable();
  return { fixture, element: fixture.nativeElement as HTMLElement };
}

describe('My orders', () => {
  it('splits open and ended orders, expired ones included in ended', async () => {
    const { fixture, element } = await setup([
      order('a', 'ProposalSent'),
      order('b', 'Cancelled'),
      order('c', 'AwaitingProposal', true),
    ]);

    const names = () => [...element.querySelectorAll('.item strong')].map((n) => n.textContent);
    expect(names()).toEqual(['Chef a']);
    expect(element.textContent).toContain('Proposta enviada');

    fixture.componentInstance['tab'].set('ended');
    await fixture.whenStable();
    expect(names()).toEqual(['Chef b', 'Chef c']);
    expect(element.textContent).toContain('A data já passou');
  });

  it('invites the client to search when there are no orders', async () => {
    const { element } = await setup([]);

    expect(element.textContent).toContain('Você ainda não tem pedidos em andamento');
    expect(element.textContent).toContain('Buscar profissionais');
  });
});
