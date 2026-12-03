# Tarefa 8, passo 3: a agenda

Base: branch `marco/tela-meu-perfil`, com o passo 1 (commit 61d95f1) e o passo 2 (commit d3250c6) já feitos. 44 testes passando no frontend.

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): a reserva deixou de travar o dia inteiro e passou a travar só o período do pedido. O texto e o código abaixo já estão com a regra nova (`bookedPeriods` no lugar do `isBooked`).

História 3: o chef marca e desmarca os dias livres com os períodos (manhã, tarde, noite). Dia passado não pode ser marcado e período reservado aparece como ocupado e travado; o resto do dia continua livre.

## O que entra neste passo

- Um componente novo, `MyAgenda`, numa subpasta da tela do passo 2: `frontend/src/app/features/professionals/my-profile/agenda/` (`my-agenda.ts`, `.html`, `.scss` e `.spec.ts`).
- Na `my-profile.html`, a agenda entra embaixo do formulário do perfil: `<app-my-agenda />`.
- Em `core/dates/date-only.ts` (do Gabriel), uma função nova `addMonths`, pra calcular o limite de 6 meses igual à API.
- No `styles.scss`, ao lado da classe `day-free` do Gabriel, as classes `day-booked` (todos os períodos reservados) e `day-partly-booked` (algum período reservado, outros livres) no calendário.

Por que um componente separado, e não tudo dentro do `MyProfile`? O perfil salva um formulário inteiro de uma vez; a agenda salva dia por dia e tem o próprio carregamento e os próprios erros. Separado, cada arquivo fica menor e cada parte tem o seu teste.

## Como funciona pra quem usa

```
+------------------------------------------------------------------+
| Agenda                                                           |
| Marque os dias em que você pode atender. Cada dia é salvo na hora.|
|                                                                  |
|  +----------------------+   Sábado, 20 de dezembro               |
|  |    dezembro 2026     |   Livre na agenda                      |
|  |  1  2  3 [4] 5  6    |                                        |
|  |  7 (8) 9 10 11 12    |   [ Manhã ] [ Tarde ] [ Noite ]        |
|  |  ...                 |   (período reservado: travado, cadeado)|
|  +----------------------+   [Salvar dia]  [Tirar da agenda]      |
|  (o) livre  (@) livre, com período reservado  (/) todo reservado |
+------------------------------------------------------------------+
```

1. O calendário mostra de hoje até 6 meses à frente. Dias antes de hoje e depois do limite ficam apagados e não dá pra clicar (é o `minDate` e o `maxDate` do `mat-calendar`, igual ao perfil público do Gabriel).
2. Dia com algum período livre fica pintado (a classe `day-free` que o Gabriel já fez). Se ele também tiver período reservado, ganha um contorno (`day-partly-booked`). Dia com todos os períodos reservados fica cinza e riscado (`day-booked`).
3. Clicou num dia, aparece o painel ao lado (embaixo, no celular):
   - **Dia fora da agenda:** nenhum período vem marcado; o chef marca os que quiser e clica em "Salvar dia".
   - **Dia livre:** os períodos dele vêm marcados; dá pra trocar e salvar, ou "Tirar da agenda".
   - **Dia com período reservado:** o período reservado vem marcado, travado e com um cadeado ("Reservado" no lugar do horário). Os outros funcionam normalmente, e "Salvar dia" manda o reservado junto. Aparece "Esse dia tem período reservado. Você pode mudar só os períodos livres." e não aparece "Tirar da agenda".
   - **Dia todo reservado:** "Todos os períodos estão reservados. Você ainda pode oferecer outro período nesse dia."
4. Sem nenhum período livre de hoje em diante, aparece um aviso: "Você ainda não tem dias livres. Marque pelo menos um pra aparecer na busca." (a busca do Gabriel só mostra quem tem algum período livre).

## 1. O limite de 6 meses igual ao da API

Arquivo: `core/dates/date-only.ts` (do Gabriel), função nova.

```ts
/**
 * Same as .NET DateOnly.AddMonths: when the day does not exist in the target month,
 * it stops at the month's last day (31/08 + 6 months = 28/02 or 29/02, not 03/03).
 */
export function addMonths(date: Date, months: number): Date {
  const target = new Date(date.getFullYear(), date.getMonth() + months, 1);
  const lastDay = new Date(target.getFullYear(), target.getMonth() + 1, 0).getDate();
  target.setDate(Math.min(date.getDate(), lastDay));
  return target;
}
```

Por que não `new Date(ano, mês + 6, dia)` direto? Porque o JavaScript "transborda": 31 de agosto mais 6 meses viraria 3 de março (fevereiro não tem 31). A API (`DateOnly.AddMonths` do .NET) para no último dia de fevereiro. Se a tela usasse a conta do JavaScript, ela deixaria clicar em 1, 2 e 3 de março e a API recusaria.

## 2. O componente

Arquivo: `agenda/my-agenda.ts`

```ts
/** Agenda of free days (task 8, story 3). Each day is saved on its own, like the API (task 7). */
@Component({
  selector: 'app-my-agenda',
  imports: [DatePipe, MatButtonModule, MatButtonToggleModule, MatDatepickerModule, MatIconModule, MatProgressSpinnerModule],
  templateUrl: './my-agenda.html',
  styleUrl: './my-agenda.scss',
})
export class MyAgenda {
  private readonly api = inject(MyProfileApi);
  private readonly calendar = viewChild(MatCalendar);

  protected readonly periods = DAY_PERIODS;
  protected readonly today = startOfToday();
  protected readonly lastDay = addMonths(this.today, AGENDA_MONTHS_AHEAD);

  /** Agenda days by date (yyyy-MM-dd), as the API returned them. */
  protected readonly days = signal(new Map<string, AgendaDay>());
  protected readonly loadError = signal('');
  protected readonly loaded = signal(false);

  protected readonly selected = signal<Date | null>(null);
  /** Periods ticked in the panel for the selected day. */
  protected readonly chosen = signal<DayPeriod[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly done = signal('');

  /** The selected day as the API has it, or null when it is not in the agenda. */
  protected readonly selectedDay = computed(() => {
    const date = this.selected();
    return date ? (this.days().get(toDateOnly(date)) ?? null) : null;
  });

  /** Periods of the selected day already paid for (locked in the panel). */
  protected readonly selectedBooked = computed(() => this.selectedDay()?.bookedPeriods ?? []);

  /** Every offered period of the selected day is booked. */
  protected readonly selectedFullyBooked = computed(() => {
    const day = this.selectedDay();
    return !!day && freePeriods(day).length === 0;
  });

  /** The search only shows professionals with at least one free (not booked) period. */
  protected readonly hasFreeDay = computed(() =>
    [...this.days().values()].some((d) => freePeriods(d).length > 0),
  );

  /** Nothing to save when no period is ticked, or when the periods did not change. */
  protected readonly canSave = computed(() => {
    const chosen = this.chosen();
    const current = this.selectedDay()?.periods ?? [];
    return chosen.length > 0 && !sameItems(chosen, current);
  });

  protected readonly dayClass: MatCalendarCellClassFunction<Date> = (date, view) => {
    if (view !== 'month') return '';
    const day = this.days().get(toDateOnly(date));
    if (!day) return '';
    if (freePeriods(day).length === 0) return 'day-booked';            // tudo reservado
    return day.bookedPeriods.length > 0 ? 'day-free day-partly-booked' : 'day-free';
  };

  protected isBooked(period: DayPeriod): boolean {
    return this.selectedBooked().includes(period);
  }

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set('');
    this.api.agenda().subscribe({
      next: (days) => {
        this.days.set(new Map(days.map((d) => [d.date, d])));
        this.loaded.set(true);
        this.refreshCalendar();
      },
      error: (err: unknown) => this.loadError.set(toApiError(err).message),
    });
  }

  protected select(date: Date | null): void {
    this.selected.set(date);
    this.error.set('');
    this.done.set('');
    // Dia novo vem sem nada marcado: o chef escolhe os períodos (decisão do grupo).
    const day = date ? this.days().get(toDateOnly(date)) : undefined;
    this.chosen.set(day ? [...day.periods] : []);
  }

  protected save(): void {
    const date = this.selected();
    if (!date || !this.canSave()) return;
    // O mat-button-toggle devolve na ordem dos cliques; a API e a tela usam a ordem do dia.
    // Os reservados vão sempre junto (os botões deles estão travados, mas a API espera a lista inteira).
    const wanted = [...this.chosen(), ...this.selectedBooked()];
    const periods = DAY_PERIODS.map((p) => p.value).filter((p) => wanted.includes(p));
    this.run(this.api.setDay(toDateOnly(date), periods), (day) => {
      this.update((days) => days.set(day.date, day));
      this.chosen.set([...day.periods]);
      this.done.set('Dia salvo.');
    });
  }

  protected remove(): void {
    const date = this.selected();
    if (!date || !this.selectedDay() || this.selectedBooked().length > 0) return;   // dia com reserva não sai
    this.run(this.api.removeDay(toDateOnly(date)), () => {
      this.update((days) => days.delete(toDateOnly(date)));
      this.chosen.set([]);
      this.done.set('Dia tirado da agenda.');
    });
  }

  /** Runs a change and shows the API's message when it fails. */
  private run<T>(request: Observable<T>, onSuccess: (value: T) => void): void {
    this.busy.set(true);
    this.error.set('');
    this.done.set('');
    request.subscribe({
      next: (value) => {
        onSuccess(value);
        this.busy.set(false);
      },
      error: (err: unknown) => {
        const apiError = toApiError(err);
        // Erro de campo (data passada, período inválido) tem a mensagem dentro de fieldErrors.
        this.error.set(Object.values(apiError.fieldErrors)[0] ?? apiError.message);
        this.busy.set(false);
        // 409: alguém reservou um período enquanto a tela estava aberta. Recarrega pra mostrar como ocupado.
        if (apiError.code === 'Agenda.DateBooked' || apiError.code === 'Agenda.PeriodBooked') this.load();
      },
    });
  }

  private update(change: (days: Map<string, AgendaDay>) => void): void {
    const days = new Map(this.days());
    change(days);
    this.days.set(days);
    this.refreshCalendar();
  }

  /** The calendar only reads dateClass when it draws the month: ask it to draw again. */
  private refreshCalendar(): void {
    this.calendar()?.updateTodaysDate();
  }
}

/** Offered periods that are not booked. */
function freePeriods(day: AgendaDay): DayPeriod[] {
  return day.periods.filter((p) => !day.bookedPeriods.includes(p));
}

function sameItems(a: readonly DayPeriod[], b: readonly DayPeriod[]): boolean {
  return a.length === b.length && a.every((p) => b.includes(p));
}
```

### Por que cada coisa está assim

- **O mapa por data (`Map<string, AgendaDay>`)** é o mesmo jeito do perfil público do Gabriel (`freeDays`): o calendário pergunta "esse dia está na agenda?" pra cada dia do mês, e o mapa responde na hora.
- **`updateTodaysDate()` depois de cada mudança.** O `mat-calendar` só olha o `dateClass` quando desenha o mês. Sem isso, o dia salvo só ficaria pintado depois de trocar de mês. O nome engana um pouco, mas é o jeito que o próprio Material oferece pra redesenhar as células.
- **O painel não aparece até o chef clicar num dia.** Antes disso, ele mostra só "Escolha um dia no calendário."
- **"Salvar dia" fica desligado** sem nenhum período marcado (a API recusaria) ou quando nada mudou (não faz sentido salvar igual).
- **Período reservado fica travado, e dia com reserva não tem "Tirar da agenda".** A API recusaria de qualquer jeito (409), mas é melhor nem oferecer. Se mesmo assim der 409 (reservaram um período enquanto a tela estava aberta), a agenda recarrega e o período aparece como reservado.
- **A data é sempre convertida com `toDateOnly` do Gabriel**, nunca com `toISOString()`, que mudaria o dia por causa do fuso.

## 3. O HTML

Arquivo: `agenda/my-agenda.html` (os trechos principais)

```html
<section class="panel agenda" aria-labelledby="agenda-title">
  <h2 id="agenda-title">Agenda</h2>
  <p class="muted">Marque os dias em que você pode atender. Cada dia é salvo na hora.</p>

  @if (loaded() && !hasFreeDay()) {
    <div class="form-alert info" role="status">
      <mat-icon>event_busy</mat-icon>
      <span>Você ainda não tem dias livres. Marque pelo menos um pra aparecer na busca.</span>
    </div>
  }

  <div class="layout">
    <div>
      <mat-calendar
        [selected]="selected()"
        (selectedChange)="select($event)"
        [minDate]="today"
        [maxDate]="lastDay"
        [dateClass]="dayClass"
      />
      <p class="legend">
        <span class="dot free"></span> Livre
        <span class="dot free partly"></span> Livre, com período reservado
        <span class="dot booked"></span> Todo reservado
      </p>
    </div>

    <div class="day" aria-live="polite">
      @if (selected(); as date) {
        <h3>{{ date | date: "EEEE, d 'de' MMMM" }}</h3>

        @if (selectedBooked().length > 0) {
          <p class="booked-note">
            <mat-icon>lock</mat-icon>
            @if (selectedFullyBooked()) {
              <span><strong>Todos os períodos estão reservados.</strong> Você ainda pode oferecer outro período nesse dia.</span>
            } @else {
              <span><strong>Esse dia tem período reservado.</strong> Você pode mudar só os períodos livres.</span>
            }
          </p>
        } @else {
          <p class="muted">{{ selectedDay() ? 'Livre na agenda' : 'Fora da agenda' }}</p>
        }

        <!-- Os três períodos do Gabriel (ícone, nome e horário), marcando vários.
             O período reservado fica marcado e travado, com cadeado e "Reservado" no lugar do horário. -->
        <mat-button-toggle-group multiple [value]="chosen()" (change)="chosen.set($event.value)"
                                 aria-label="Períodos livres no dia">
          @for (period of periods; track period.value) {
            <mat-button-toggle [value]="period.value" [disabled]="isBooked(period.value)">
              <mat-icon>{{ isBooked(period.value) ? 'lock' : period.icon }}</mat-icon> {{ period.label }}
              <small>{{ isBooked(period.value) ? 'Reservado' : period.hours }}</small>
            </mat-button-toggle>
          }
        </mat-button-toggle-group>

        <div class="actions">
          <button mat-flat-button type="button" [disabled]="busy() || !canSave()" (click)="save()">Salvar dia</button>
          @if (selectedDay() && selectedBooked().length === 0) {
            <button mat-stroked-button type="button" [disabled]="busy()" (click)="remove()">Tirar da agenda</button>
          }
        </div>
        <!-- "Dia salvo." / "Dia tirado da agenda." ou a mensagem de erro da API. -->
      } @else {
        <p class="muted">Escolha um dia no calendário.</p>
      }
    </div>
  </div>
</section>
```

A legenda escreve "Livre", "Livre, com período reservado" e "Todo reservado" além da cor, pra quem não distingue as cores. E o painel do dia diz em texto o estado ("Livre na agenda", "Fora da agenda", "Esse dia tem período reservado", "Todos os períodos estão reservados"), e cada período reservado diz "Reservado".

## 4. Os estilos

- `agenda/my-agenda.scss`: calendário à esquerda e painel do dia à direita (um embaixo do outro no celular), legenda com as bolinhas, botões dos períodos quebrando linha se faltar espaço.
- `styles.scss` (global, igual ao `day-free` do Gabriel, porque as células do calendário não recebem o estilo do componente):

```scss
// Days with a booked period that still have free ones (dateClass "day-partly-booked").
.mat-calendar-body-cell.day-partly-booked:not(.mat-calendar-body-disabled) .mat-calendar-body-cell-content {
  box-shadow: inset 0 0 0 2px var(--mat-sys-outline);
}

// Fully booked calendar days (dateClass "day-booked") on the professional's agenda.
.mat-calendar-body-cell.day-booked .mat-calendar-body-cell-content {
  background: var(--mat-sys-surface-container-highest);
  color: var(--mat-sys-on-surface-variant);
  text-decoration: line-through;
}
```

## Testes deste passo

Arquivo novo: `agenda/my-agenda.spec.ts`, mais um teste do `addMonths` num `date-only.spec.ts` novo.

| Teste | O que confere |
|---|---|
| `addMonths` | 03/12 + 6 meses = 03/06; 31/08 + 6 meses = 28/02 (ou 29/02 em ano bissexto) |
| `marks free, partly booked and fully booked days` | O `dayClass` devolve `day-free`, `day-free day-partly-booked` e `day-booked` |
| `warns when there is no free day` | Agenda só com dia todo reservado mostra o aviso "Você ainda não tem dias livres..." |
| `puts a new day in the agenda with the periods the professional picks` | Dia fora da agenda vem sem nada marcado e com "Salvar dia" desligado; marca noite e manhã, salva, manda `["Morning","Evening"]` na ordem do dia e mostra "Dia salvo." |
| `removes a free day` | "Tirar da agenda" chama o DELETE e o dia sai do mapa |
| `locks the booked period and keeps the rest of the day editable` | Manhã reservada: botão travado com "Reservado", sem "Tirar da agenda"; marcar a tarde e salvar manda `["Morning","Afternoon","Evening"]` |
| `says when every period of the day is booked` | Dia todo reservado mostra "Todos os períodos estão reservados." |
| `reloads the agenda when a period was booked meanwhile` | O PUT volta 409 `Agenda.PeriodBooked`: mostra a mensagem da API e busca a agenda de novo |

E no fim, dentro da pasta `frontend`, as três verificações do CI.

## Decisões deste passo

- Dia novo vem sem nenhum período marcado: o chef marca só o que quiser.
- O dia todo reservado fica cinza e riscado. Com a reserva por período, o dia com só parte reservada ganhou um contorno.
- A tela foi conferida no navegador, com a API e o banco de desenvolvimento.

Implementado neste passo: 8 testes novos, 52 testes passando no frontend, build de produção e Prettier ok.
