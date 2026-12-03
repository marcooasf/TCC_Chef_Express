# Tarefa 7, passo 2: o caso de uso da agenda (Application e Infrastructure)

Base: branch `marco/agenda`, com o passo 1 já feito (commit 4c7127c). 152 testes passando.

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): a reserva deixou de travar o dia inteiro e passou a travar só o período do pedido. O texto e o código abaixo já estão com a regra nova (`BookedPeriods` no lugar do `IsBooked`).

## O que entra neste passo

Arquivos novos numa pasta nova, `backend/src/ChefExpress.Application/Professionals/MyAgenda/`, com a mesma estrutura do "Meu Perfil" da tarefa 6:

| Meu Perfil (tarefa 6) | Agenda (tarefa 7) |
|---|---|
| `MyProfileDtos.cs` | `MyAgendaDtos.cs` |
| `MyProfileValidator.cs` | `MyAgendaValidator.cs` |
| `IMyProfileService.cs` / `MyProfileService.cs` | `IMyAgendaService.cs` / `MyAgendaService.cs` |
| (usava o `ProfessionalErrors` do Gabriel) | `AgendaErrors.cs` |

Fora da pasta:

- um método novo no `IProfessionalProfileRepository` e no `ProfessionalProfileRepository` (Infrastructure)
- uma linha no `DependencyInjection.cs` da Application

### 1. O que entra e o que sai (DTOs)

Arquivo: `MyAgendaDtos.cs`

```csharp
// Corpo do PUT /api/professionals/me/available-dates/{date}.
// A data vem na rota, então aqui só vão os períodos. A lista aceita null
// só pra o validador responder "Escolha pelo menos um período".
public sealed record SetAvailableDateRequest(IReadOnlyList<DayPeriods>? Periods);

// Um dia da agenda, do jeito que a tela recebe.
public sealed record AvailableDateResponse(
    DateOnly Date,
    IReadOnlyList<DayPeriods> Periods,         // todos os oferecidos, reservados incluídos, ex: ["Morning", "Evening"]
    IReadOnlyList<DayPeriods> BookedPeriods)   // os já pagos, ex: ["Morning"]: a tela mostra travados
{
    // O Split() do Gabriel transforma as flags em lista, na ordem manhã, tarde, noite.
    public static AvailableDateResponse From(AvailableDate day) =>
        new(day.Date, day.Periods.Split(), day.BookedPeriods.Split());
}
```

### 2. Os erros da agenda

Arquivo: `AgendaErrors.cs`. Mesmo jeito do `ProfessionalErrors` do Gabriel.

```csharp
public static class AgendaErrors
{
    // 409 no DELETE: o dia tem algum período com pedido pago.
    public static readonly Error DateBooked = new(
        "Agenda.DateBooked",
        "Esse dia tem período reservado e não pode ser removido. Você pode tirar só os períodos livres.",
        ErrorType.Conflict);

    // 409 no PUT: a lista nova deixou de fora um período reservado.
    // Ex.: "A manhã já está reservada e não pode ser tirada." / "A manhã e a noite já estão reservadas e não podem ser tiradas."
    public static Error PeriodBooked(DayPeriods periods) { ... }

    // 404: tentou remover um dia que não está na agenda.
    public static readonly Error DateNotFound = new(
        "Agenda.DateNotFound",
        "Esse dia não está na sua agenda.",
        ErrorType.NotFound);
}
```

Esses dois não são "erro de campo" (o que a pessoa digitou está certo, o problema é o estado do dia), então voltam como mensagem geral, igual ao "Profissional não encontrado". O campo `code` da resposta (`Agenda.DateBooked`, `Agenda.PeriodBooked`) deixa a tela tratar cada caso, por exemplo atualizando o calendário.

### 3. Validação com mensagem em português

Arquivo: `MyAgendaValidator.cs`. Recebe o "hoje" de fora (o serviço passa o `clock.Today()` do Gabriel, no horário de Brasília). Assim o validador não depende do relógio e os testes conseguem fixar o dia.

```csharp
internal static class MyAgendaValidator
{
    // Decisão do grupo: a agenda abre até 6 meses pra frente.
    public const int MaxMonthsAhead = 6;

    private static readonly DayPeriods[] SinglePeriods = [DayPeriods.Morning, DayPeriods.Afternoon, DayPeriods.Evening];

    // PUT: confere a data e os períodos.
    public static Dictionary<string, string[]> ValidateSet(DateOnly date, SetAvailableDateRequest request, DateOnly today)
    {
        var errors = ValidateDate(date, today);

        if (request.Periods is not { Count: > 0 })
            errors["periods"] = ["Escolha pelo menos um período (manhã, tarde ou noite)."];
        // O JSON aceita também "All" ou números (ex: 8). Aqui só passa Morning, Afternoon ou Evening, um por item.
        else if (request.Periods.Any(p => !SinglePeriods.Contains(p)))
            errors["periods"] = ["Período inválido. Use Morning, Afternoon ou Evening."];

        // Dia que já está no limite de 6 meses é aceito.
        var lastDay = today.AddMonths(MaxMonthsAhead);
        if (date > lastDay)
            errors["date"] = [$"A agenda pode ser aberta até 6 meses à frente (até {lastDay:dd/MM/yyyy})."];

        return errors;
    }

    // DELETE: só confere se a data não passou. Um dia além de 6 meses não está na agenda,
    // então ali o resultado natural é o 404, sem precisar de outra mensagem.
    public static Dictionary<string, string[]> ValidateRemove(DateOnly date, DateOnly today) =>
        ValidateDate(date, today);

    private static Dictionary<string, string[]> ValidateDate(DateOnly date, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (date < today)
            errors["date"] = ["Essa data já passou. Escolha um dia de hoje em diante."];
        return errors;
    }
}
```

Hoje conta como dia válido: o chef pode marcar que está livre hoje à noite.

Por que dia passado não pode nem ser removido? Porque ele faz parte do histórico (um dia passado e reservado é um pedido que aconteceu). E ele já não aparece no GET, então a tela nunca vai mostrar um botão pra isso.

Por que a data do formato `dd/MM/yyyy` usa a cultura fixa? Vou formatar com `CultureInfo.InvariantCulture`, senão num servidor em inglês a barra poderia virar outra coisa. Mostrei sem isso acima só pra ficar mais fácil de ler.

### 4. O repositório: carregar o perfil com a agenda

No `IProfessionalProfileRepository` (da tarefa 6) entra um método novo:

```csharp
// O perfil de quem está logado, com os dias da agenda a partir de "from" (hoje).
// Os dias passados não são carregados: a agenda só mexe de hoje em diante,
// e assim a consulta não cresce com o tempo.
Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(Guid userId, DateOnly from, CancellationToken cancellationToken = default);
```

E na Infrastructure, no `ProfessionalProfileRepository`:

```csharp
// Sem AsNoTracking: o serviço muda a agenda e depois salva.
// O Include com Where (filtered include) traz só os dias de hoje em diante.
public Task<ProfessionalProfile?> GetWithAgendaByUserIdAsync(
    Guid userId, DateOnly from, CancellationToken cancellationToken = default) =>
    db.ProfessionalProfiles
        .Include(p => p.AvailableDates.Where(d => d.Date >= from))
        .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
```

Por que não reaproveitar o `GetByUserIdAsync` da tarefa 6? Ele traz usuário e especialidades, que a agenda não usa, e não traz os dias. Um método pra cada tela deixa cada consulta só com o que precisa.

Isso é seguro com o "colocar dia" do passo 1? Sim: o validador barra qualquer data antes de hoje, então todo dia que a rota mexe já está carregado. Não tem como o `SetAvailableDate` achar que um dia não existe só porque ele não foi carregado.

### 5. O serviço que junta tudo

Arquivo: `MyAgendaService.cs`

```csharp
internal sealed class MyAgendaService(
    IProfessionalProfileRepository profiles,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IMyAgendaService       // o mesmo TimeProvider que a busca do Gabriel usa
{
    // GET: dias de hoje em diante, em ordem de data. Os períodos reservados vêm marcados em BookedPeriods.
    public async Task<Result<IReadOnlyList<AvailableDateResponse>>> ListAsync(
        Guid userId, CancellationToken cancellationToken = default)
    {
        var profile = await profiles.GetWithAgendaByUserIdAsync(userId, clock.Today(), cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        return profile.AvailableDates
            .OrderBy(d => d.Date)
            .Select(AvailableDateResponse.From)
            .ToList();
    }

    // PUT: valida, coloca ou troca os períodos e salva.
    public async Task<Result<AvailableDateResponse>> SetAsync(
        Guid userId, DateOnly date, SetAvailableDateRequest request, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();

        // 1. Data ou períodos com erro? Devolve tudo de uma vez, sem ir no banco.
        var errors = MyAgendaValidator.ValidateSet(date, request, today);
        if (errors.Count > 0)
            return Error.Validation(errors);

        // 2. Acha o perfil, já com a agenda.
        var profile = await profiles.GetWithAgendaByUserIdAsync(userId, today, cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        // 3. Junta a lista numa flag só: ["Morning", "Evening"] vira Morning | Evening.
        //    Período repetido não atrapalha: Morning | Morning continua Morning.
        var periods = request.Periods!.Aggregate(DayPeriods.None, (all, p) => all | p);

        // 4. Período reservado tem que continuar na lista: responde 409 com a mensagem em português,
        //    antes de chegar na trava do Domain (que lançaria exceção). Os livres podem mudar à vontade.
        var removed = (profile.FindAvailableDate(date)?.BookedPeriods ?? DayPeriods.None) & ~periods;
        if (removed != DayPeriods.None)
            return AgendaErrors.PeriodBooked(removed);

        var day = profile.SetAvailableDate(date, periods);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AvailableDateResponse.From(day);
    }

    // DELETE: devolve null quando deu certo, ou o erro.
    public async Task<Error?> RemoveAsync(Guid userId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var today = clock.Today();

        var errors = MyAgendaValidator.ValidateRemove(date, today);
        if (errors.Count > 0)
            return Error.Validation(errors);

        var profile = await profiles.GetWithAgendaByUserIdAsync(userId, today, cancellationToken);
        if (profile is null)
            return ProfessionalErrors.NotFound;

        // Qualquer período reservado impede apagar o dia.
        if (profile.FindAvailableDate(date) is { HasBookings: true })
            return AgendaErrors.DateBooked;

        if (!profile.RemoveAvailableDate(date))
            return AgendaErrors.DateNotFound;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return null;
    }
}
```

Por que o `RemoveAsync` devolve `Error?`, e não um `Result` como os outros? O `Result<T>` do projeto sempre carrega um valor, e o DELETE não tem valor pra devolver (a resposta é 204, sem corpo). Em vez de inventar um valor só pra preencher, ou mexer no `Result` que todo mundo usa, o método devolve só o erro: `null` quer dizer que deu certo. O controller fica `error is null ? NoContent() : this.ToProblem(error)`.

E no `DependencyInjection.cs` da Application, uma linha nova, embaixo da do Meu Perfil:

```csharp
services.AddScoped<IMyAgendaService, MyAgendaService>();
```

O `TimeProvider` já está registrado (o Gabriel registrou pra busca), então não precisa de mais nada.

## Testes deste passo

Arquivo novo: `backend/tests/ChefExpress.UnitTests/Application/MyAgendaServiceTests.cs`. Usa repositório e banco "de mentira", como os do Meu Perfil, e um relógio fixo, como os da busca do Gabriel (meio-dia de 30/11/2026 em Brasília). Roda sem MariaDB.

| Teste | O que confere |
|---|---|
| `List_returns_days_in_date_order_with_booked_periods_marked` | Lista em ordem de data, com os períodos reservados em `BookedPeriods` |
| `List_for_a_user_without_profile_is_not_found` | Usuário sem perfil recebe 404 |
| `Set_adds_a_day_and_saves` | Dia novo entra com os períodos em ordem (`["Morning","Evening"]`) e salva |
| `Set_twice_changes_the_periods_without_a_second_day` | Mandar o mesmo dia de novo só troca os períodos |
| `Today_is_accepted` | Hoje pode ser marcado |
| `Past_date_is_a_validation_error` | Ontem dá erro em `date` e não salva |
| `Date_after_six_months_is_a_validation_error` | Hoje + 6 meses passa, um dia depois não |
| `Missing_or_invalid_periods_are_validation_errors` | Lista vazia, null e "All" dão erro em `periods` |
| `Free_periods_of_a_day_with_a_booking_can_change` | Com a manhã reservada, trocar a tarde e a noite funciona |
| `Booked_periods_cannot_be_taken_out` | Tirar um período reservado dá 409 `Agenda.PeriodBooked`, com a mensagem certa pra um e pra dois períodos |
| `Remove_takes_the_day_out` | Remove e salva |
| `Removing_a_day_not_in_the_agenda_is_not_found` | 404 e não salva |
| `Day_with_a_booked_period_cannot_be_removed` | 409 e não salva |
| `Removing_a_past_date_is_a_validation_error` | Ontem dá erro em `date` |

## Uma limitação que já existia

Se a data na rota vier num formato errado (`/available-dates/20-12-2026`) ou um período vier escrito errado (`"Noite"`), quem responde é o próprio ASP.NET, antes do nosso código, com um 400 em inglês. É o mesmo que já acontece hoje no Meu Perfil se alguém mandar `"basePrice": "abc"`. A tela nunca manda isso (ela usa o calendário e os botões de período), então não vale a pena traduzir agora. Se o grupo quiser, dá pra resolver pra API inteira numa tarefa separada.

## Decisões deste passo

- As mensagens de erro estão aprovadas.
- Hoje conta como dia válido.

Implementado no commit deste passo: 168 testes passando (16 novos, contando cada caso do teste de períodos inválidos) e `dotnet format` ok.
