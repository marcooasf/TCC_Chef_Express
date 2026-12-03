# Tarefa 8, passo 2: a tela do perfil

Base: branch `marco/tela-meu-perfil`, com o passo 1 já feito (commit 61d95f1): `MyProfileApi` e os modelos.

## O que entra neste passo

- Uma pasta nova `frontend/src/app/features/professionals/my-profile/`, com `my-profile.ts`, `my-profile.html`, `my-profile.scss` e `my-profile.spec.ts`. Fica junto das telas do Gabriel (`search`, `profile`, `card`).
- No `app.routes.ts`, a rota `meu-perfil` deixa de abrir a página provisória e passa a abrir a tela nova.

A agenda entra no passo 3, como um componente separado dentro desta mesma página. Neste passo a página tem só a parte do perfil.

## 1. O componente

Arquivo: `my-profile.ts`

```ts
/** Same as the API: blank (only spaces) counts as empty. */
const NOT_BLANK = /\S/;

/** "Meu perfil e agenda" (task 8): the professional edits the profile; the agenda comes in the next part. */
@Component({
  selector: 'app-my-profile',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatChipsModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatSelectModule,
    MoneyInput,
  ],
  templateUrl: './my-profile.html',
  styleUrl: './my-profile.scss',
})
export class MyProfile {
  private readonly api = inject(MyProfileApi);

  protected readonly states = STATES;
  // A lista de especialidades do Gabriel (buscada uma vez e guardada).
  protected readonly skills = toSignal(inject(ProfessionalsApi).skills(), { initialValue: [] });

  /**
   * Última versão salva na API. Os avisos seguem ela, e não o que está sendo digitado:
   * "ainda não aparece na busca" só some depois de salvar de verdade.
   */
  protected readonly profile = signal<Profile | null>(null);
  protected readonly loadError = signal('');
  protected readonly saving = signal(false);
  protected readonly error = signal('');
  protected readonly saved = signal(false);

  // As mesmas regras da API (MyProfileValidator), pra avisar antes de mandar.
  protected readonly form = inject(NonNullableFormBuilder).group({
    description: [
      '',
      [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(DESCRIPTION_MAX)],
    ],
    basePrice: [
      null as number | null,
      [Validators.required, Validators.min(0.01), Validators.max(BASE_PRICE_MAX)],
    ],
    city: ['', [Validators.required, Validators.pattern(NOT_BLANK), Validators.maxLength(CITY_MAX)]],
    state: [null as string | null, Validators.required],
    neighborhood: ['', Validators.maxLength(NEIGHBORHOOD_MAX)],
    skillIds: [[] as number[], Validators.required], // lista vazia conta como "não preenchido"
  });

  // Mensagens embaixo de cada campo. Iguais às da API, pra o chef ver o mesmo texto
  // tanto quando a tela barra quanto quando a API barra.
  protected readonly message = fieldMessage;
  protected readonly descriptionMax = DESCRIPTION_MAX;
  protected readonly descriptionMessages = {
    required: 'Conte um pouco sobre você e o seu trabalho.',
    pattern: 'Conte um pouco sobre você e o seu trabalho.',
    maxlength: `A descrição deve ter no máximo ${DESCRIPTION_MAX} caracteres.`,
  };
  protected readonly priceMessages = {
    required: 'Informe o valor da hora.',
    min: 'O valor da hora deve ser maior que zero.',
    max: `O valor da hora deve ser no máximo R$ ${formatMoney(BASE_PRICE_MAX)}.`,
  };
  protected readonly cityMessages = {
    required: 'Informe a cidade onde você atende.',
    pattern: 'Informe a cidade onde você atende.',
    maxlength: `A cidade deve ter no máximo ${CITY_MAX} caracteres.`,
  };
  protected readonly stateMessages = { required: 'Escolha a UF.' };
  protected readonly neighborhoodMessages = {
    maxlength: `O bairro deve ter no máximo ${NEIGHBORHOOD_MAX} caracteres.`,
  };
  protected readonly skillMessages = { required: 'Escolha pelo menos uma especialidade.' };

  /** What is still missing for the profile to show up in the search (story 2). */
  protected readonly missing = computed(() => {
    const p = this.profile();
    if (!p || p.isComplete) return '';
    const items: string[] = [];
    if (!p.city || !p.state) items.push('cidade e UF');
    if (p.basePrice <= 0) items.push('valor da hora');
    if (p.skills.length === 0) items.push('pelo menos uma especialidade');
    return joinWithAnd(items); // "cidade e UF, valor da hora e pelo menos uma especialidade"
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set('');
    this.api.get().subscribe({
      next: (profile) => this.show(profile),
      error: (err: unknown) => this.loadError.set(toApiError(err).message),
    });
  }

  protected submit(): void {
    this.saved.set(false);
    if (this.form.invalid) {
      this.form.markAllAsTouched(); // mostra os erros de todos os campos de uma vez
      return;
    }
    this.saving.set(true);
    this.error.set('');

    const value = this.form.getRawValue();
    this.api
      .update({
        description: value.description.trim(),
        basePrice: value.basePrice,
        city: value.city.trim(),
        state: value.state,
        neighborhood: value.neighborhood.trim() || null,
        skillIds: value.skillIds,
      })
      .subscribe({
        next: (profile) => {
          this.show(profile);
          this.saving.set(false);
          this.saved.set(true);
        },
        error: (err: unknown) => {
          // Mesmo jeito do cadastro do Gabriel: erro de campo vai pra baixo do campo;
          // o resto (sem conexão, 500) vai pro aviso em cima do formulário.
          const apiError = toApiError(err);
          if (!applyServerErrors(this.form, apiError)) this.error.set(apiError.message);
          this.saving.set(false);
        },
      });
  }

  /** Puts the saved profile on the screen. A new profile comes with price 0 and empty UF: the form shows them empty. */
  private show(profile: Profile): void {
    this.profile.set(profile);
    this.form.reset({
      description: profile.description ?? '',
      basePrice: profile.basePrice > 0 ? profile.basePrice : null,
      city: profile.city,
      state: profile.state || null,
      neighborhood: profile.neighborhood ?? '',
      skillIds: profile.skills.map((s) => s.id),
    });
  }
}

/** ["a", "b", "c"] → "a, b e c". */
function joinWithAnd(items: string[]): string {
  return items.length > 1 ? `${items.slice(0, -1).join(', ')} e ${items.at(-1)}` : (items[0] ?? '');
}
```

### Por que cada coisa está assim

- **Os avisos olham pro perfil salvo, não pro formulário.** Se o chef preencher a cidade e ainda não salvar, o perfil continua fora da busca. Então o aviso só muda depois que a API confirma.
- **Valor 0 e UF vazia aparecem como campo vazio.** O perfil nasce com `basePrice: 0` e `state: ""` (tarefa 6). Mostrar "R$ 0,00" pareceria um valor escolhido; vazio deixa claro que falta preencher.
- **Só espaços conta como vazio** (`Validators.pattern(/\S/)`), igual à API. Sem isso, a tela deixaria mandar "   " e a API devolveria o erro; com isso, o chef vê o aviso na hora.
- **A tela repete as regras da API, mas a API continua mandando.** Se algum limite mudar lá e não aqui, o erro da API aparece embaixo do campo do mesmo jeito (`applyServerErrors`).
- **"Perfil salvo."** aparece depois de salvar e some assim que o chef mexe no formulário de novo.

## 2. O HTML

Arquivo: `my-profile.html` (os trechos principais)

```html
<div class="container page">
  <header class="head">
    <span class="eyebrow">Área do profissional</span>
    <h1>Meu perfil e agenda</h1>
    <p class="lead">O que você escreve aqui é o que os clientes veem na busca e no seu perfil.</p>
  </header>

  @if (loadError()) {
    <!-- Não carregou: mensagem e "Tentar de novo", como na busca do Gabriel. -->
    <div class="form-alert" role="alert">...</div>
    <button mat-stroked-button type="button" (click)="load()">Tentar de novo</button>
  } @else if (!profile()) {
    <div class="skeleton form-skeleton" aria-busy="true"></div>
  } @else {
    @let p = profile()!;

    <!-- Avisos da história 2 -->
    @if (!p.isComplete) {
      <div class="form-alert info" role="status">
        <mat-icon>visibility_off</mat-icon>
        <span>
          <strong>Seu perfil ainda não aparece na busca.</strong>
          Falta preencher: {{ missing() }}.
        </span>
      </div>
    } @else if (!p.hasLocation) {
      <div class="form-alert info" role="status">
        <mat-icon>location_off</mat-icon>
        <span>
          <strong>Não encontramos {{ p.city }}, {{ p.state }} no mapa.</strong>
          Você aparece na busca por cidade e UF, mas não na busca "perto de mim".
          Confira se o nome da cidade está certo.
        </span>
      </div>
    } @else {
      <p class="public-link">
        <mat-icon>visibility</mat-icon>
        Seu perfil está na busca.
        <a [routerLink]="['/profissionais', p.id]">Ver como os clientes veem</a>
      </p>
    }

    <form class="panel profile-form" [formGroup]="form" (ngSubmit)="submit()" novalidate>
      <h2>Sobre você</h2>

      @if (error()) {
        <div class="form-alert" role="alert">...</div>
      }

      <mat-form-field appearance="outline" class="full">
        <mat-label>Descrição</mat-label>
        <textarea matInput formControlName="description" rows="5" [maxlength]="descriptionMax"
          placeholder="Conte sua experiência, o tipo de evento que atende e o que inclui no serviço."></textarea>
        <mat-hint align="end">{{ form.controls.description.value.length }} / {{ descriptionMax }}</mat-hint>
        <mat-error>{{ message(form.controls.description, descriptionMessages) }}</mat-error>
      </mat-form-field>

      <mat-form-field appearance="outline" class="price">
        <mat-label>Valor da hora</mat-label>
        <span matTextPrefix>R$&nbsp;</span>
        <input matInput appMoneyInput formControlName="basePrice" placeholder="0,00" />
        <mat-error>{{ message(form.controls.basePrice, priceMessages) }}</mat-error>
      </mat-form-field>

      <div class="address">
        <!-- Cidade, UF (mat-select com as 27 do STATES) e bairro (opcional), cada um com o seu mat-error. -->
      </div>

      <fieldset class="skills">
        <legend>Especialidades</legend>
        <!-- Chips que marcam e desmarcam. O mat-chip-listbox já funciona com formControlName. -->
        <mat-chip-listbox multiple formControlName="skillIds" aria-label="Especialidades">
          @for (skill of skills(); track skill.id) {
            <mat-chip-option [value]="skill.id">{{ skill.name }}</mat-chip-option>
          }
        </mat-chip-listbox>
        @if (form.controls.skillIds.touched && form.controls.skillIds.invalid) {
          <p class="field-error" role="alert">{{ message(form.controls.skillIds, skillMessages) }}</p>
        }
      </fieldset>

      <div class="actions">
        @if (saved() && form.pristine) {
          <span class="saved" role="status"><mat-icon>check_circle</mat-icon> Perfil salvo.</span>
        }
        <button mat-flat-button type="submit" [disabled]="saving()">
          @if (saving()) { <mat-spinner diameter="18" class="spinner" /> }
          Salvar perfil
        </button>
      </div>
    </form>

    <!-- Passo 3: a agenda entra aqui, embaixo do perfil. -->
  }
</div>
```

Por que chips pras especialidades? São 5 opções, e o chef costuma marcar 1 ou 2. Com chips, todas ficam à vista e um clique marca ou desmarca. Um `mat-select` com várias opções esconderia as escolhas dentro de uma lista.

As especialidades ficam fora de um `mat-form-field` (o Material não tem chips "dentro de campo" pra seleção), por isso o erro delas é um `<p class="field-error">` próprio, com o mesmo visual do `mat-error`.

O link "Ver como os clientes veem" só aparece com o perfil completo, porque a rota pública do Gabriel devolve 404 pra perfil incompleto.

## 3. O estilo

Arquivo: `my-profile.scss`. Usa as classes globais que já existem (`container`, `panel`, `eyebrow`, `lead`, `form-alert`, `skeleton`) e só acrescenta o arranjo da página:

- página com largura máxima de leitura (cerca de 880px), centralizada
- cidade, UF e bairro lado a lado em telas largas (`grid` com 3 colunas), um embaixo do outro no celular
- valor da hora com largura menor (não precisa ocupar a linha toda)
- botão "Salvar perfil" alinhado à direita, com o "Perfil salvo." do lado

## 4. A rota

No `app.routes.ts`, a rota `meu-perfil` continua com o mesmo título e os mesmos guards (`authGuard` e `roleGuard('Professional')`). Só troca a página provisória pela tela nova:

```ts
{
  path: 'meu-perfil',
  title: title('Meu perfil e agenda'),
  canActivate: [authGuard, roleGuard('Professional')],
  loadComponent: () =>
    import('./features/professionals/my-profile/my-profile').then((m) => m.MyProfile),
},
```

A página provisória continua existindo, porque as rotas de pedidos (tarefas 12 a 17) ainda usam.

## Testes deste passo

Arquivo novo: `my-profile.spec.ts`. Mesmo jeito do teste do perfil público do Gabriel: o `HttpTestingController` finge a API, e o teste olha o que aparece na tela.

| Teste | O que confere |
|---|---|
| `shows what is missing on a new profile` | Perfil novo: formulário vazio (sem "R$ 0,00") e o aviso "Falta preencher: cidade e UF, valor da hora e pelo menos uma especialidade." |
| `does not send an invalid form` | Clicar em salvar com tudo vazio mostra os erros embaixo dos campos e não chama a API |
| `shows the API field errors under each field` | A API devolve 400 com erro em `city`: a mensagem dela aparece embaixo da cidade |
| `saves the profile and updates the warnings` | Salva com os textos sem espaços sobrando, o aviso some, aparece "Perfil salvo." e o link "Ver como os clientes veem" |
| `warns when the map did not find the city` | Perfil completo com `hasLocation: false` mostra o aviso do mapa |

## Decisões deste passo

- Especialidades em chips.
- Os textos dos avisos estão aprovados.

Implementado neste passo: 5 testes novos, 44 testes passando no frontend, build de produção e Prettier ok.
