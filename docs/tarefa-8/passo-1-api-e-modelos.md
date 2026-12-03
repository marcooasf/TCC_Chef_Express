# Tarefa 8, passo 1: a conversa com a API (modelos e serviço)

Tarefa 8 do backlog: tela "Meu perfil e agenda" (Angular).

Histórias 2 e 3: o chef edita descrição, valor da hora, cidade, UF, bairro e especialidades, vê se o perfil já aparece na busca, e marca no calendário os dias livres com os períodos (manhã, tarde, noite).

Base: main atualizada (commit da06e4f, já com as tarefas 6 e 7 dos PRs #9 e #10).
Branch de trabalho: `marco/tela-meu-perfil`.

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): a reserva deixou de travar o dia inteiro e passou a travar só o período do pedido. O texto e o código abaixo já estão com a regra nova (`bookedPeriods` no lugar do `isBooked`).

## Antes de começar: o que já existe no frontend

O Gabriel deixou muita coisa pronta nas telas de busca e de perfil público. A ideia é reaproveitar tudo isso, e não criar de novo:

| O que a tela precisa | Onde já existe |
|---|---|
| Rota `meu-perfil`, só pra Profissional logado | `app.routes.ts` (hoje abre a página provisória) |
| Link "Meu perfil e agenda" no topo, e o Profissional cai nessa tela depois do login | `header.ts` e `auth.navigation.ts` |
| Token mandado em toda chamada | `auth.interceptor.ts` |
| Lista de especialidades, buscada uma vez só | `ProfessionalsApi.skills()` |
| Modelo `Skill` (id e nome) | `professionals.models.ts` |
| Períodos: tipo `DayPeriod`, nomes, ícones e horários ("Manhã", "até 12h") | `day-periods.ts` |
| Transformar erro da API em mensagem e erros por campo | `toApiError` em `core/api/api-error.ts` |
| Colocar o erro da API embaixo do campo certo do formulário | `applyServerErrors` e `fieldMessage` em `core/api/form-errors.ts` |
| Campo de dinheiro que digita da direita pra esquerda (1 → 0,01) | `MoneyInput` em `shared/money-input` |
| Lista das 27 UFs | `STATES` em `core/config/states.ts` |
| Ler e escrever datas `yyyy-MM-dd` sem o problema do fuso | `parseDateOnly`, `toDateOnly`, `startOfToday` em `core/dates/date-only.ts` |
| Calendário do Material com dias destacados | `mat-calendar` com `dateClass` no perfil público, e a classe `day-free` no `styles.scss` |

## O plano em 3 passos

1. **Conversa com a API**, este arquivo. Os modelos (o formato dos dados) e o serviço que chama as 5 rotas das tarefas 6 e 7. Sem tela ainda.
2. **Tela do perfil**. O formulário com os erros embaixo de cada campo, os avisos de "ainda não aparece na busca" e "o mapa não achou a cidade", e a troca da página provisória pela tela nova na rota `meu-perfil`.
3. **Agenda**. O calendário pra marcar e desmarcar dias com os períodos, sem dia passado e com o dia reservado aparecendo como ocupado.

No fim, dentro da pasta `frontend`, as verificações do CI: `npx prettier --check src`, `npx ng build --configuration production` e `npx ng test --watch=false`.

### Como a tela vai ficar (rascunho)

Uma página só, com duas partes, uma embaixo da outra (no celular também):

```
+--------------------------------------------------------------+
| Meu perfil e agenda                                          |
| [!] Seu perfil ainda não aparece na busca. Falta: ...        |
+--------------------------------------------------------------+
| Sobre você                                                   |
|  Descrição ______________________________________________   |
|  Valor da hora  R$ ____                                      |
|  Cidade ________   UF [SC v]   Bairro ________               |
|  Especialidades  (Churrasco) (Confeitaria) (Jantar ...)      |
|                                           [Salvar perfil]    |
+--------------------------------------------------------------+
| Agenda                                                       |
|  +-----------------+   Sábado, 20/12                         |
|  |   calendário    |   [Manhã] [Tarde] [Noite]               |
|  |  livre / ocupado|   [Salvar dia]  [Tirar da agenda]       |
|  +-----------------+                                         |
+--------------------------------------------------------------+
```

- **O perfil** tem um botão "Salvar perfil", porque a rota `PUT /api/professionals/me` recebe o formulário inteiro de uma vez.
- **A agenda** salva dia por dia, como a API da tarefa 7 funciona: clicou no dia, escolheu os períodos, "Salvar dia". Não tem um "salvar tudo" no fim, então o chef não perde o que marcou se fechar a página.

## Passo 1: modelos e serviço

### 1. Os modelos

Arquivo novo: `frontend/src/app/core/professionals/my-profile.models.ts`

Ficam num arquivo separado do `professionals.models.ts` do Gabriel, porque aquele é da busca e do perfil público (o que qualquer pessoa vê), e este é só do chef logado. Os dois usam o mesmo `Skill` e o mesmo `DayPeriod`.

```ts
import { DayPeriod } from './day-periods';
import { Skill } from './professionals.models';

/** GET and PUT /api/professionals/me (task 6). */
export interface MyProfile {
  id: string;
  name: string;
  photoUrl: string | null;
  // Perfil recém criado: descrição null, cidade e UF vazias e valor da hora 0.
  description: string | null;
  city: string;
  state: string;
  neighborhood: string | null;
  basePrice: number;
  skills: Skill[];
  /** False while address, price or skills are missing: the profile is not in the search yet. */
  isComplete: boolean;
  /** False when the map did not find the city: the search still works by city and UF. */
  hasLocation: boolean;
  updatedAt: string;
}

/** Body of PUT /api/professionals/me: the whole form is always sent. */
export interface UpdateMyProfileRequest {
  description: string;
  basePrice: number | null;
  city: string;
  state: string | null;
  neighborhood: string | null;
  skillIds: number[];
}

/** A day of the professional's agenda (task 7). */
export interface AgendaDay {
  /** yyyy-MM-dd */
  date: string;
  /** Periods offered, booked ones included, in day order (Morning, Afternoon, Evening). */
  periods: DayPeriod[];
  /** Periods already paid for: shown locked, they cannot be taken out. The rest of the day stays free. */
  bookedPeriods: DayPeriod[];
}

/** Same rules as the API (ProfessionalProfile and MyAgendaValidator). */
export const DESCRIPTION_MAX = 2000;
export const BASE_PRICE_MAX = 10_000;
export const CITY_MAX = 100;
export const NEIGHBORHOOD_MAX = 100;
export const AGENDA_MONTHS_AHEAD = 6;
```

Por que repetir os limites aqui? Pra tela já avisar enquanto o chef digita (por exemplo, "no máximo 2000 caracteres"), sem precisar ir até a API. A API continua conferindo tudo de novo: se um dia os números mudarem lá e esquecerem daqui, o erro da API aparece embaixo do campo do mesmo jeito. É o mesmo combinado que o Gabriel usou no cadastro (`NAME_MAX`, `PASSWORD_MIN`).

### 2. O serviço

Arquivo novo: `frontend/src/app/core/professionals/my-profile.api.ts`

Mesmo jeito do `ProfessionalsApi` do Gabriel: um serviço `providedIn: 'root'`, uma função por rota, e o token entra sozinho pelo interceptor.

```ts
import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { DayPeriod } from './day-periods';
import { AgendaDay, MyProfile, UpdateMyProfileRequest } from './my-profile.models';

/** "Meu perfil e agenda" of the logged-in professional (tasks 6 and 7). */
@Injectable({ providedIn: 'root' })
export class MyProfileApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/professionals/me`;

  get(): Observable<MyProfile> {
    return this.http.get<MyProfile>(this.baseUrl);
  }

  update(request: UpdateMyProfileRequest): Observable<MyProfile> {
    return this.http.put<MyProfile>(this.baseUrl, request);
  }

  /** Days from today on, in date order, booked ones included. */
  agenda(): Observable<AgendaDay[]> {
    return this.http.get<AgendaDay[]>(`${this.baseUrl}/available-dates`);
  }

  /** Puts the day in the agenda or changes its periods. `date` is yyyy-MM-dd. */
  setDay(date: string, periods: DayPeriod[]): Observable<AgendaDay> {
    return this.http.put<AgendaDay>(`${this.baseUrl}/available-dates/${date}`, { periods });
  }

  removeDay(date: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/available-dates/${date}`);
  }
}
```

A data entra na URL já no formato `yyyy-MM-dd` (quem chama usa o `toDateOnly` do Gabriel). Não precisa de `encodeURIComponent`, porque esse formato só tem números e hífen.

## Testes deste passo

Arquivo novo: `frontend/src/app/core/professionals/my-profile.api.spec.ts`. Mesmo jeito do `auth.service.spec.ts`: o `HttpTestingController` finge a API e o teste confere se cada função chama a rota certa, com o método e o corpo certos.

```ts
describe('MyProfileApi', () => {
  function setup() {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    return { api: TestBed.inject(MyProfileApi), http: TestBed.inject(HttpTestingController) };
  }

  it('saves the whole profile form with PUT', () => {
    const { api, http } = setup();
    const form: UpdateMyProfileRequest = {
      description: 'Churrasco para festas.',
      basePrice: 150,
      city: 'Blumenau',
      state: 'SC',
      neighborhood: null,
      skillIds: [2, 4],
    };
    api.update(form).subscribe();

    const request = http.expectOne('/api/professionals/me');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual(form);
  });

  it('puts a day in the agenda with its periods', () => {
    const { api, http } = setup();
    api.setDay('2026-12-20', ['Morning', 'Evening']).subscribe();

    const request = http.expectOne('/api/professionals/me/available-dates/2026-12-20');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ periods: ['Morning', 'Evening'] });
  });

  it('removes a day from the agenda', () => {
    const { api, http } = setup();
    api.removeDay('2026-12-20').subscribe();

    expect(http.expectOne('/api/professionals/me/available-dates/2026-12-20').request.method).toBe(
      'DELETE',
    );
  });
});
```

Os dois GET (`get` e `agenda`) não ganham teste só deles: eles vão ser testados junto com as telas, nos passos 2 e 3, que é onde dá pra ver se o que volta da API aparece certo.

## Decisões deste passo

- Página única, com o perfil em cima e a agenda embaixo.
- A agenda salva dia por dia, sem um "salvar tudo" no fim.

Implementado no commit 61d95f1: 3 testes novos, 39 testes passando no frontend.
