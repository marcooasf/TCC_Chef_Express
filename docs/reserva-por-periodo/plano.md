# Reserva por período: plano

Regra nova do grupo: a reserva não trava mais o dia inteiro, só o período do pedido (manhã, tarde ou noite). Se a manhã do dia 10 foi paga, a tarde e a noite do dia 10 continuam livres pra outros pedidos.

Base: main atualizada (commit 1d327b0, com a tarefa 12 do PR #12). Branch: `marco/reserva-por-periodo`.

A tarefa 15 (pagamento, do Gabriel) ainda não começou, então hoje ninguém reserva nada pela API: só o seeder das contas de teste. Isso deixa a mudança mais segura, porque os únicos dados reservados no banco são os de teste.

## 1. A sugestão (`BookedPeriods`) e se tem um jeito melhor

**Sugestão do grupo:** trocar o `IsBooked` (bool) por `BookedPeriods` (flags `DayPeriods`, igual ao `Periods`), com `FreePeriods` calculado e `Book(period)`.

**Minha avaliação: é o melhor caminho, com três ajustes.** Comparei com duas alternativas:

| Jeito | Como seria | Por que não |
|---|---|---|
| Uma linha por dia **e por período** na `available_dates` | Dia 10 manhã, dia 10 tarde e dia 10 noite viram 3 linhas | Muda o modelo inteiro da agenda (a tela e a API trabalham com "o dia e seus períodos"), triplica as linhas e as consultas da busca do Gabriel teriam que juntar linhas. Muito trabalho pra mesma informação |
| Não guardar a reserva: calcular a partir dos pedidos `Confirmed` | "A manhã do dia 10 está reservada se existe pedido confirmado pra ela" | Uma fonte só da verdade, mas a busca e a agenda passariam a depender da tabela de pedidos em toda consulta, e o seeder teria que criar pedidos falsos só pra ter dias reservados nas contas de teste |
| **`BookedPeriods` (flags) ao lado do `Periods`** | Mesma linha, uma coluna a mais | **Escolhido.** Uma coluna `tinyint` a mais, as consultas continuam simples e o único lugar que reserva é o `Order.ConfirmPayment` |

**Os três ajustes:**

1. **`BookedPeriods` sempre dentro de `Periods`.** Um período reservado continua sendo um período que o chef oferece. Assim: `Periods` = o que o chef oferece no dia; `BookedPeriods` = a parte disso que já foi paga; `FreePeriods` = o resto. Isso também decide a migration: um dia com `IsBooked = true` vira `BookedPeriods = Periods` (todos os períodos **que ele tinha**), e não `BookedPeriods = 7` (manhã, tarde e noite). Se o dia tinha só a noite, marcar os três quebraria a regra.
2. **Na busca, o período livre é calculado com XOR (`Periods ^ BookedPeriods`).** Como o reservado está sempre dentro do oferecido, tirar um do outro é o mesmo que o XOR, e o MariaDB faz isso direto num `tinyint`. O `~` (NOT) também funcionaria, mas no MariaDB ele vira um número de 64 bits, o que deixa a consulta mais difícil de ler.
3. **O `IsBooked` some, e entram dois nomes que não deixam dúvida:** `IsFullyBooked` (todos os períodos oferecidos estão reservados) e `HasBookings` (algum está). Com reserva por período, "o dia está reservado?" deixou de ter uma resposta só.

## 2. Domain

### `AvailableDate`

```csharp
public DayPeriods Periods { get; private set; } = DayPeriods.All;   // o que o chef oferece (já existia)
public DayPeriods BookedPeriods { get; private set; }                // a parte disso já paga (nova; começa vazia)

/// <summary>Periods still free: offered and not booked.</summary>
public DayPeriods FreePeriods => Periods & ~BookedPeriods;
public bool HasBookings => BookedPeriods != DayPeriods.None;
public bool IsFullyBooked => FreePeriods == DayPeriods.None;

public void SetPeriods(DayPeriods periods)
{
    if (!periods.IsValid())
        throw new ArgumentException(...);                            // igual a antes
    // Regra nova: período reservado não pode sair da lista.
    if ((BookedPeriods & ~periods) != DayPeriods.None)
        throw new InvalidOperationException($"Booked periods ({BookedPeriods}) cannot be removed from {Date}.");
    Periods = periods;
}

/// <summary>Books periods that are free (task 15 books one: the order's period).</summary>
public void Book(DayPeriods periods)
{
    if (!periods.IsValid())
        throw new ArgumentException(...);
    if ((periods & ~FreePeriods) != DayPeriods.None)
        throw new InvalidOperationException($"{periods} is not free on {Date}.");   // já reservado ou não oferecido
    BookedPeriods |= periods;
}
```

A trava que antes eu tinha deixado só no perfil (porque o seeder do Gabriel mudava períodos de dias reservados) agora pode ficar no próprio `SetPeriods`: ela só impede **tirar** um período reservado, e o seeder novo (seção 4) nunca faz isso.

### `ProfessionalProfile`

```csharp
public AvailableDate SetAvailableDate(DateOnly date, DayPeriods periods)
{
    var existing = FindAvailableDate(date);
    if (existing is null)
        return AddAvailableDate(date, periods);

    existing.SetPeriods(periods);   // antes: "dia reservado não muda". Agora: pode mudar os livres; os reservados ficam
    Touch();
    return existing;
}

public bool RemoveAvailableDate(DateOnly date)
{
    var existing = FindAvailableDate(date);
    if (existing is null)
        return false;
    if (existing.HasBookings)       // antes: IsBooked. Agora: qualquer período reservado impede apagar o dia
        throw new InvalidOperationException(...);
    ...
}
```

### `Order`

```csharp
// O pedido só nasce num período livre.
public static bool IsFree(ProfessionalProfile professional, DateOnly date, DayPeriods period) =>
    professional.FindAvailableDate(date) is { } day && day.FreePeriods.HasFlag(period);

public void ConfirmPayment(AvailableDate day, DateOnly today)
{
    ...
    day.Book(Period);               // antes: day.Book() reservava o dia inteiro
    SetStatus(OrderStatus.Confirmed);
}

/// <summary>Same professional, day and period: only one of them can be paid (task 15 cancels the others).</summary>
public bool CompetesWith(Order other) =>
    other.Id != Id && other.ProfessionalProfileId == ProfessionalProfileId && other.Date == Date && other.Period == Period;
```

**Cancelar os outros pedidos** depois do pagamento continua sendo do service da tarefa 15 (do Gabriel), como estava combinado. O que muda é o filtro: antes "mesmo chef e mesmo dia", agora "mesmo chef, mesmo dia **e mesmo período**". O `CompetesWith` deixa essa regra num lugar só, pra tarefa 15 só usar.

## 3. Application

### `AvailableDateResponse` (a agenda do chef)

```csharp
public sealed record AvailableDateResponse(
    DateOnly Date,
    IReadOnlyList<DayPeriods> Periods,         // o que o chef oferece, incluindo os reservados (como antes)
    IReadOnlyList<DayPeriods> BookedPeriods)   // novo, no lugar do IsBooked: quais já foram pagos
{
    public static AvailableDateResponse From(AvailableDate day) =>
        new(day.Date, day.Periods.Split(), day.BookedPeriods.Split());
}
```

Exemplo: `{ "date": "2026-12-10", "periods": ["Morning", "Afternoon", "Evening"], "bookedPeriods": ["Morning"] }`.

O corpo do `PUT` não muda: `{ "periods": [...] }` continua sendo a lista **completa** do que o chef oferece no dia, com os reservados incluídos. A tela manda os reservados marcados e travados (seção 5).

### `MyAgendaService`

| Rota | Antes | Agora |
|---|---|---|
| `PUT` num dia com algum período reservado | 409 sempre | Pode, desde que os reservados continuem na lista. Se faltar algum: 409 `Agenda.PeriodBooked`, "A manhã já está reservada e não pode ser tirada." |
| `DELETE` num dia com algum período reservado | 409 | 409 igual, com texto novo: "Esse dia tem período reservado e não pode ser removido. Você pode tirar só os períodos livres." |

O nome do período na mensagem vem do mesmo jeito que a tela do Gabriel mostra ("A manhã", "A tarde", "A noite"; com mais de um, "A manhã e a noite já estão reservadas...").

## 4. Infrastructure

### `AvailableDateConfiguration`

- `BookedPeriods`: coluna `tinyint unsigned`, igual à `Periods`. O valor padrão é 0 (nada reservado), que já é o padrão do C#, então não precisa do `HasSentinel` que o Gabriel usou no `Periods`.
- O índice `(Date, IsBooked)` sai (a coluna some) e entra um índice só em `Date`, que é o que a busca por data usa.

### Migration `BookByPeriod`

Criada com `dotnet ef`, e depois ajustada à mão pra converter os dados (o EF só gera a troca de colunas):

```csharp
protected override void Up(MigrationBuilder migrationBuilder)
{
    migrationBuilder.AddColumn<byte>("BookedPeriods", "available_dates", type: "tinyint unsigned", nullable: false, defaultValue: (byte)0);

    // Dia todo reservado vira "todos os períodos que o dia tinha" reservados.
    migrationBuilder.Sql("UPDATE available_dates SET BookedPeriods = Periods WHERE IsBooked = 1;");

    migrationBuilder.DropIndex("IX_available_dates_Date_IsBooked", "available_dates");
    migrationBuilder.DropColumn("IsBooked", "available_dates");
    migrationBuilder.CreateIndex("IX_available_dates_Date", "available_dates", "Date");
}

protected override void Down(MigrationBuilder migrationBuilder)
{
    // Volta: qualquer período reservado marca o dia inteiro (é o máximo que a coluna antiga sabe guardar).
    migrationBuilder.AddColumn<bool>("IsBooked", "available_dates", type: "tinyint(1)", nullable: false, defaultValue: false);
    migrationBuilder.Sql("UPDATE available_dates SET IsBooked = 1 WHERE BookedPeriods <> 0;");
    ... (índices de volta e DropColumn BookedPeriods)
}
```

### `ProfessionalSearchRepository` (busca e perfil público do Gabriel)

Todas as condições `!d.IsBooked && (d.Periods & period) == period` viram "o período pedido está livre e o dia tem algum período livre":

```csharp
// Livre = oferecido e não reservado. Como BookedPeriods está sempre dentro de Periods, é o XOR dos dois.
.Where(p => p.AvailableDates.Any(d => d.Date >= today
    && (d.Periods ^ d.BookedPeriods) != DayPeriods.None            // o dia ainda tem algo livre
    && ((d.Periods ^ d.BookedPeriods) & period) == period))        // e o período filtrado (se houver) está livre
```

E onde a busca e o perfil público devolvem os períodos do dia (`nextAvailablePeriods` e `availableDates[].periods`), passam a devolver **só os livres** (`d.Periods ^ d.BookedPeriods`). A tela do Gabriel já mostra "ocupado" pros períodos que não vêm na lista, então ela não precisa mudar.

### Seeder (`SeedDate`, `SeedAgenda`, `DevDataSeeder`)

- `SeedDate(..., bool Booked)` vira `SeedDate(..., DayPeriods Booked = DayPeriods.None)`. Os dias de teste que hoje são `Booked: true` (Bruno e Lúcia) viram `Booked: DayPeriods.All`, com o mesmo resultado de antes.
- **Um cenário novo pra regra nova:** a Ana (conta principal) ganha a **manhã do dia 10 reservada**, com a tarde e a noite livres. É o caso que dá pra ver na tela da agenda e na busca ("dia 10, manhã" não acha a Ana; "dia 10, noite" acha).
- `SeedAgenda.Plan`: o `ToBook` passa a dizer **quais períodos** reservar; os dias com algum período reservado nunca são apagados; e o ajuste de períodos sempre mantém os reservados (`seed | reservados`), pra nunca tirar um período reservado, nem os reservados durante os testes. Continua valendo "nunca desfaz uma reserva".
- `DevDataSeeder.Apply` muda a ordem: primeiro ajusta os períodos, depois reserva (o `Book` só aceita período que o dia oferece).

## 5. Frontend

### Agenda do Meu Perfil (`MyAgenda`)

- Modelo: `AgendaDay.isBooked` vira `bookedPeriods: DayPeriod[]`.
- **Calendário:** dia com algum período livre fica "livre" (cor de sempre); dia com **todos** os períodos reservados fica cinza e riscado (como hoje). Dia **parcialmente** reservado ganha uma marca a mais: um contorno em volta do número, com "Livre, com período reservado" na legenda.
- **Painel do dia:** os três botões de período continuam. O período reservado aparece **marcado, travado** (botão desligado) e com um cadeado e "Reservado" no lugar do horário. Os outros funcionam como hoje. "Salvar dia" manda os reservados junto.
- **"Tirar da agenda"** só aparece se o dia não tiver nada reservado. Com algum período reservado, aparece a frase: "Esse dia tem período reservado. Você pode tirar só os períodos livres."
- O aviso "Você ainda não tem dias livres" passa a olhar se existe algum dia com período **livre**.

### Perfil público e busca (do Gabriel)

Não mudam: a API passa a mandar só os períodos livres, e as telas já mostram o resto como "ocupado". Vou conferir no navegador com a Ana no dia 10.

## 6. README e docs

- **README:** a linha da `available_dates` (`IsBooked` vira `BookedPeriods`), a convenção da agenda, a resposta da rota da agenda, a migration nova na lista e o cenário novo da Ana na tabela das contas de teste.
- **`docs/tarefa-12/passo-1-status-e-tabelas.md` e `docs/tarefa-12/CONTINUAR.md`:** "reserva o dia inteiro" e "outros pedidos do mesmo dia" viram "reserva o período" e "outros pedidos do mesmo dia e mesmo período", com o `CompetesWith`.
- **Docs antigos das tarefas 7 e 8** (os passos com código comentado): são o registro de como cada tarefa foi feita, então eu não reescrevo o código deles. Acrescento só um aviso no topo de cada arquivo que fala de `IsBooked`: "A reserva passou a ser por período; veja docs/reserva-por-periodo."
- **`ChefExpress.Api.http`:** o comentário "reservados marcados com isBooked".

## 7. Testes

**Backend (ajustados e novos):**

| Onde | O que confere |
|---|---|
| `DomainModelTests` | Reservar a manhã deixa tarde e noite livres; reservar de novo a manhã falha; reservar período que o dia não oferece falha |
| `ProfessionalProfileTests` | Com a manhã reservada: pode trocar a tarde e a noite; não pode tirar a manhã; não pode apagar o dia |
| `OrderTests` | Pedido na noite de um dia com a manhã reservada pode; pedido na manhã não pode; pagar reserva só o período do pedido; dois pedidos em períodos diferentes do mesmo dia podem ser pagos os dois; `CompetesWith` |
| `MyAgendaServiceTests` | `bookedPeriods` na resposta; PUT mantendo os reservados funciona; PUT tirando um reservado dá 409 com a mensagem; DELETE de dia com reserva dá 409 |
| `SeedAgendaTests` | Reserva parcial no plano; período reservado durante os testes nunca é tirado nem desfeito |
| `DevSeedDataTests` | O cenário de reserva parcial existe |

**Banco de verdade:** aplicar a migration no MariaDB de desenvolvimento, conferir que os dias reservados do Bruno e da Lúcia viraram `BookedPeriods = Periods`, e testar a busca e a agenda com a manhã do dia 10 da Ana.

**Frontend:** `my-agenda.spec.ts` (dia parcialmente reservado: botão travado, "Salvar dia" manda o reservado junto, sem "Tirar da agenda") e a classe do calendário.

**No fim**, como você pediu: `dotnet test` e `dotnet format --verify-no-changes ...` na pasta `backend`; `npx prettier --check src --end-of-line auto`, `npx ng build --configuration production` e `npx ng test --watch=false` na pasta `frontend`.

## Decisões

- Os três ajustes da seção 1 estão aprovados (reservado sempre dentro do oferecido; XOR na busca; `IsFullyBooked` e `HasBookings` no lugar do `IsBooked`).
- O cenário de teste é a Ana, com a manhã do dia 10 reservada.
- Os docs antigos das tarefas 7, 8 e 12 foram reescritos com o código novo (com um aviso no topo de cada um), pra não ficarem confusos.

## Resultado

- **Backend:** 192 testes passando, `dotnet format` ok, `has-pending-model-changes` sem diferenças.
- **Migration aplicada no MariaDB de desenvolvimento:** os 6 dias que estavam reservados (Bruno e Lúcia) viraram `BookedPeriods = Periods`. O índice `(Date, IsBooked)` saiu e entrou o de `Date`.
- **Testado com a API nova e a Ana (manhã do dia 10 reservada):** a busca no dia 10 de manhã não acha a Ana; de noite e sem período acha, com `["Afternoon","Evening"]`; o perfil público mostra só tarde e noite; a Lúcia (tudo reservado) continua fora da busca; a agenda mostra `bookedPeriods: ["Morning"]`; tirar a tarde funciona; tirar a manhã dá 409 "A manhã já está reservada e não pode ser tirada."; apagar o dia dá 409. O dia 10 voltou ao estado do seeder no fim.
- **Frontend:** 53 testes passando, Prettier ok (`--end-of-line auto`), build de produção sem avisos.
