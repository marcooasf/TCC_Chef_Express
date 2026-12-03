import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OrdersApi } from './orders.api';

function setup() {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  return { api: TestBed.inject(OrdersApi), http: TestBed.inject(HttpTestingController) };
}

describe('OrdersApi', () => {
  it('creates an order with POST', () => {
    const { api, http } = setup();
    const body = {
      professionalId: 'p1',
      date: '2026-12-10',
      period: 'Evening' as const,
      serviceType: 'Event' as const,
      serviceMode: 'FullService' as const,
      guestCount: 20,
      description: 'Jantar',
    };
    api.create(body).subscribe();

    const request = http.expectOne('/api/orders');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(body);
  });

  it('calls each action on its own route', () => {
    const { api, http } = setup();
    api
      .sendProposal('o1', { hours: 4, ingredients: 'Carnes', hourlyRate: 80, ingredientsCost: 80 })
      .subscribe();
    api.acceptProposal('o1').subscribe();
    api.rejectProposal('o1').subscribe();
    api.decline('o1', 'Sem agenda').subscribe();
    api.cancel('o1', null).subscribe();
    api.sendMessage('o1', 'Olá').subscribe();

    expect(http.expectOne('/api/orders/o1/proposals').request.body).toEqual({
      hours: 4,
      ingredients: 'Carnes',
      hourlyRate: 80,
      ingredientsCost: 80,
    });
    http.expectOne('/api/orders/o1/proposal/accept');
    http.expectOne('/api/orders/o1/proposal/reject');
    expect(http.expectOne('/api/orders/o1/decline').request.body).toEqual({ reason: 'Sem agenda' });
    expect(http.expectOne('/api/orders/o1/cancel').request.body).toEqual({ reason: null });
    expect(http.expectOne('/api/orders/o1/messages').request.body).toEqual({ text: 'Olá' });
  });
});
