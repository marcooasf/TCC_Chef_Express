import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { provideBrazilianLocale } from '../../../core/locale/locale.providers';
import { Order, OrderMessage, Proposal, ServiceFee } from '../../../core/orders/orders.models';
import { OrderDetail } from './order-detail';

const CLIENT_ID = 'client-1';
const CHEF_USER_ID = 'chef-user-1';

const proposalForClient: Proposal = {
  id: 'pr1',
  hours: 4,
  hourlyRate: 80,
  ingredients: 'Carnes e utensílios',
  ingredientsCost: 80,
  servicePrice: 400,
  clientFee: 20,
  clientTotal: 420,
  professionalFee: null,
  professionalNet: null,
  status: 'Pending',
  sentAt: '2026-12-03T12:00:00Z',
  respondedAt: null,
};

function order(overrides: Partial<Order>): Order {
  return {
    id: 'o1',
    status: 'AwaitingProposal',
    isExpired: false,
    date: '2026-12-10',
    period: 'Evening',
    serviceType: 'Event',
    serviceMode: 'FullService',
    guestCount: 20,
    description: 'Jantar de aniversário',
    closeReason: null,
    viewerRole: 'Client',
    client: { id: CLIENT_ID, name: 'Carla Mendes' },
    professional: {
      id: 'p1',
      userId: CHEF_USER_ID,
      name: 'Ana Souza',
      photoUrl: null,
      hourlyRate: 25,
    },
    proposals: [],
    actions: ['SendMessage', 'Cancel'],
    paidAt: null,
    review: null,
    createdAt: '2026-12-03T12:00:00Z',
    updatedAt: '2026-12-03T12:00:00Z',
    ...overrides,
  };
}

async function setup(data: Order, me: string, messages: OrderMessage[] = [], fee?: ServiceFee) {
  TestBed.configureTestingModule({
    imports: [OrderDetail],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      provideBrazilianLocale(),
      { provide: AuthService, useValue: { user: signal({ id: me }) } },
    ],
  });
  const fixture = TestBed.createComponent(OrderDetail);
  fixture.componentRef.setInput('id', 'o1');
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  http
    .expectOne('/api/orders/service-fee')
    .flush(fee ?? { side: data.viewerRole, percent: 0.05, minimum: 10 });
  http.expectOne('/api/orders/o1').flush(data);
  http.expectOne('/api/orders/o1/messages').flush(messages);
  await fixture.whenStable();

  const element = fixture.nativeElement as HTMLElement;
  const button = (text: string) =>
    [...element.querySelectorAll<HTMLButtonElement>('button')].find((b) =>
      b.textContent?.includes(text),
    );
  return { fixture, http, element, button, component: fixture.componentInstance };
}

describe('Order detail', () => {
  it('shows the client their own fee and the buttons they can use', async () => {
    const { fixture, http, element, button } = await setup(
      order({
        status: 'ProposalSent',
        proposals: [proposalForClient],
        actions: ['SendMessage', 'AcceptProposal', 'RejectProposal', 'Cancel'],
      }),
      CLIENT_ID,
    );

    expect(element.textContent).toContain('Taxa de serviço');
    expect(element.textContent).toContain('Total a pagar');
    expect(element.textContent).not.toContain('Você recebe');
    expect(button('Aceitar proposta')).toBeTruthy();
    expect(button('Enviar proposta')).toBeUndefined();

    button('Aceitar proposta')!.click();
    http.expectOne({ method: 'POST', url: '/api/orders/o1/proposal/accept' }).flush(
      order({
        status: 'AwaitingPayment',
        proposals: [{ ...proposalForClient, status: 'Accepted' }],
        actions: ['SendMessage', 'Pay', 'Cancel'],
      }),
    );
    await fixture.whenStable();

    expect(element.textContent).toContain('Aguardando pagamento');

    // Task 15: paying asks for a confirmation first, then books the period.
    button('Pagar')!.click();
    await fixture.whenStable();
    expect(element.textContent).toContain('Pagamento simulado: nenhum valor é cobrado de verdade.');
    http.expectNone({ method: 'POST', url: '/api/orders/o1/pay' });

    button('Confirmar pagamento')!.click();
    http.expectOne({ method: 'POST', url: '/api/orders/o1/pay' }).flush(
      order({
        status: 'Confirmed',
        proposals: [{ ...proposalForClient, status: 'Accepted' }],
        actions: ['SendMessage'],
        paidAt: '2026-12-03T22:30:00Z',
      }),
    );
    await fixture.whenStable();

    expect(element.textContent).toContain('Pagamento confirmado');
    expect(element.textContent).toContain('Noite de 10/12 está reservada.');
    expect(button('Pagar')).toBeUndefined();
  });

  it('lets the client confirm the service and review it once', async () => {
    const { fixture, http, element, button, component } = await setup(
      order({ status: 'Delivered', actions: ['SendMessage', 'Complete'] }),
      CLIENT_ID,
    );

    button('Confirmar que foi realizado')!.click();
    http
      .expectOne({ method: 'POST', url: '/api/orders/o1/complete' })
      .flush(order({ status: 'Completed', actions: ['Review'] }));
    await fixture.whenStable();

    expect(element.textContent).toContain('Como foi o serviço?');
    expect(button('Enviar avaliação')!.disabled).toBe(true); // no rating yet
    (element.querySelector('[aria-label="4 estrelas"]') as HTMLButtonElement).click();
    component['reviewComment'].setValue('  Muito bom  ');
    await fixture.whenStable();
    button('Enviar avaliação')!.click();

    const request = http.expectOne({ method: 'POST', url: '/api/orders/o1/review' });
    expect(request.request.body).toEqual({ rating: 4, comment: 'Muito bom' });
    request.flush(
      order({
        status: 'Completed',
        actions: [],
        review: { rating: 4, comment: 'Muito bom', createdAt: '2026-12-11T12:00:00Z' },
      }),
    );
    await fixture.whenStable();

    expect(element.textContent).toContain('Sua avaliação');
    expect(element.textContent).not.toContain('Como foi o serviço?');
  });

  it('shows why a payment failed when the period was taken meanwhile', async () => {
    const { fixture, http, element, button } = await setup(
      order({ status: 'AwaitingPayment', actions: ['SendMessage', 'Pay', 'Cancel'] }),
      CLIENT_ID,
    );

    button('Pagar')!.click();
    await fixture.whenStable();
    button('Confirmar pagamento')!.click();
    http
      .expectOne({ method: 'POST', url: '/api/orders/o1/pay' })
      .flush(
        { title: 'Outro cliente acabou de reservar esse período. Nada foi cobrado.', status: 409 },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();

    expect(element.textContent).toContain('Outro cliente acabou de reservar esse período.');
  });

  it('lets the professional send a proposal with a live preview of what they receive', async () => {
    const { fixture, http, element, button, component } = await setup(
      order({ viewerRole: 'Professional', actions: ['SendMessage', 'SendProposal', 'Decline'] }),
      CHEF_USER_ID,
      [],
      { side: 'Professional', percent: 0.05, minimum: 5 },
    );

    // The hourly rate starts from the profile (R$ 25); "Leva tudo" adds the ingredients cost.
    expect(component['proposalForm'].controls.hourlyRate.value).toBe(25);
    component['proposalForm'].patchValue({
      hours: 4,
      ingredients: '  Carnes  ',
      ingredientsCost: 20,
    });
    await fixture.whenStable();
    expect(element.textContent).toContain('4 h × R$');
    expect(element.textContent).toContain('120,00'); // 4 × 25 + 20
    expect(element.textContent).toContain('você recebe R$');
    expect(element.textContent).toContain('114,00');

    button('Enviar proposta')!.click();
    const request = http.expectOne({ method: 'POST', url: '/api/orders/o1/proposals' });
    expect(request.request.body).toEqual({
      hours: 4,
      ingredients: 'Carnes',
      hourlyRate: 25,
      ingredientsCost: 20,
    });
  });

  it('sends messages and keeps a closed order read only', async () => {
    const messages: OrderMessage[] = [
      { id: 'm1', authorId: CHEF_USER_ID, text: 'Oi, Carla!', sentAt: '2026-12-03T12:00:00Z' },
    ];
    const { fixture, http, element, component } = await setup(order({}), CLIENT_ID, messages);

    expect(element.textContent).toContain('Oi, Carla!');
    component['messageText'].setValue('Olá!');
    element.querySelector<HTMLFormElement>('form.compose')!.dispatchEvent(new Event('submit'));
    http
      .expectOne({ method: 'POST', url: '/api/orders/o1/messages' })
      .flush({ id: 'm2', authorId: CLIENT_ID, text: 'Olá!', sentAt: '2026-12-03T12:01:00Z' });
    await fixture.whenStable();

    expect([...element.querySelectorAll('.messages li.mine')].length).toBe(1);

    component['order'].set(order({ status: 'Cancelled', actions: [] }));
    await fixture.whenStable();
    expect(element.querySelector('form.compose')).toBeNull();
    expect(element.textContent).toContain('a conversa fica só pra leitura');
  });

  it('says when the order is not found', async () => {
    TestBed.configureTestingModule({
      imports: [OrderDetail],
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideBrazilianLocale(),
        { provide: AuthService, useValue: { user: signal({ id: CLIENT_ID }) } },
      ],
    });
    const fixture = TestBed.createComponent(OrderDetail);
    fixture.componentRef.setInput('id', 'o1');
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http
      .expectOne('/api/orders/o1')
      .flush({ title: 'Pedido não encontrado.' }, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Pedido não encontrado');
  });
});
