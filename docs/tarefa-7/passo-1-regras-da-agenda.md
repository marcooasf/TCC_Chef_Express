# Tarefa 7, passo 1: as regras da agenda (Domain)

Tarefa 7 do backlog: "Rotas da agenda de datas livres (C#)".

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): a reserva deixou de travar o dia inteiro e passou a travar só o período do pedido. O texto e o código abaixo já estão com a regra nova (`BookedPeriods` no lugar do `IsBooked`).

História 3: o chef logado lista, adiciona e remove os próprios dias livres, escolhendo os períodos do dia (manhã, tarde, noite). Período já reservado aparece como ocupado e não pode ser tirado; um dia com período reservado não pode ser removido, mas os períodos livres dele podem mudar.

Base: main atualizada (commit 8b0ca7d, já com a tarefa 6 do PR #9).
Branch de trabalho: `marco/agenda`.

## Antes de começar: o que já existe

De novo, boa parte o Gabriel já deixou pronta (tarefa 2 e busca):

| O que precisa | Situação na main |
|---|---|
| Tabela `available_dates` (um dia por linha, com os períodos oferecidos `Periods` e os reservados `BookedPeriods`) | Já existe |
| Um dia por profissional (índice único em perfil + data) | Já existe |
| Períodos do dia (`DayPeriods`: Morning, Afternoon, Evening, guardados como flags) | Já existe |
| `IsValid()` e `Split()` dos períodos (o `Split` transforma em lista, ex: `["Morning","Evening"]`) | Já existe |
| `AddAvailableDate` no perfil (cria o dia, ou devolve o que já existe sem mudar nada) | Já existe |
| `SetPeriods` e `Book(períodos)` no `AvailableDate` (o `SetPeriods` já não deixa tirar período reservado) | Já existe |
| "Hoje" no horário de Brasília (`clock.Today()` em `BrazilTime`) | Já existe, a busca usa |
| Trocar os períodos de um dia que já está na agenda, respeitando a reserva | **Falta** |
| Remover um dia da agenda, respeitando a reserva | **Falta** |
| Rotas do chef logado | **Falta** |

Não precisa de migration: a tabela já está certa.

## O plano em 3 passos

Igual à tarefa 6:

1. **Regras da agenda (Domain)**, este arquivo. Os métodos que colocam, mudam e tiram um dia da agenda, e a regra do período reservado.
2. **Caso de uso (Application e Infrastructure)**. DTOs, validação com mensagens em português (incluindo "data que já passou", com o horário de Brasília), o serviço e a busca no banco.
3. **Rotas (Api)**. O controller, os exemplos no `.http` e o teste de verdade no MariaDB.

### As rotas que vão sair no passo 3

Já mostro aqui pra vocês aprovarem o desenho logo, porque ele define o que o passo 1 e o passo 2 precisam ter:

| Rota | O que faz | Respostas |
|---|---|---|
| `GET /api/professionals/me/available-dates` | Lista os dias de hoje em diante, em ordem de data, com os períodos oferecidos e os reservados | 200 |
| `PUT /api/professionals/me/available-dates/2026-12-20` | Coloca o dia na agenda com os períodos do corpo, ou troca os períodos se o dia já estiver lá | 200 com o dia salvo, 400, 409 se tirar um período reservado |
| `DELETE /api/professionals/me/available-dates/2026-12-20` | Tira o dia da agenda | 204, 400, 404 se não estiver na agenda, 409 se tiver período reservado |

Corpo do PUT:

```json
{ "periods": ["Morning", "Evening"] }
```

Resposta de cada dia (no GET e no PUT):

```json
{ "date": "2026-12-20", "periods": ["Morning", "Evening"], "bookedPeriods": ["Morning"] }
```

Por que o dia vai na rota, e não um id?

- **Cada chef só tem um registro por dia** (o índice único do Gabriel). Então a data já identifica o dia sozinha, e a tela não precisa guardar id nenhum: clicou no dia 20 do calendário, manda `/2026-12-20`.
- **Um PUT só pra adicionar e alterar.** "Coloca o dia 20 com manhã e noite" dá o mesmo resultado se for mandado uma vez ou duas. Se fosse um POST pra adicionar e um PUT pra alterar, a tela teria que saber antes se o dia já existe, e clicar duas vezes em "salvar" poderia dar erro de dia repetido.
- **Os períodos vão como lista** (`["Morning","Evening"]`), igual à busca do Gabriel já devolve no `nextAvailablePeriods`. A tela usa o mesmo formato nos dois lugares.

## Passo 1: o que muda no `ProfessionalProfile`

Arquivo: `backend/src/ChefExpress.Domain/Professionals/ProfessionalProfile.cs`

A ideia é a mesma da tarefa 6: a lista `AvailableDates` só muda por métodos do perfil, que conferem a regra antes. O `AddAvailableDate` do Gabriel fica como está, porque o seeder dos dados de teste usa ele.

### 1. Colocar ou trocar os períodos de um dia

```csharp
/// <summary>
/// Puts the day in the agenda with these periods, or changes the periods if the day is already there.
/// Booked periods cannot be taken out; the free ones can change.
/// </summary>
public AvailableDate SetAvailableDate(DateOnly date, DayPeriods periods)
{
    var existing = FindAvailableDate(date);

    // Dia novo: usa o AddAvailableDate do Gabriel, que já confere se os períodos são válidos.
    if (existing is null)
        return AddAvailableDate(date, periods);

    // História 3: o período reservado não pode sair. Quem confere é o próprio SetPeriods do AvailableDate,
    // que recusa período vazio ou inválido e também uma lista sem algum período reservado.
    // É a última barreira: o serviço do passo 2 confere antes e devolve 409 com mensagem em português.
    existing.SetPeriods(periods);
    Touch();
    return existing;
}
```

### 2. Tirar um dia da agenda

```csharp
/// <summary>Removes a day. Returns false if the day was not in the agenda. A day with any booked period cannot be removed.</summary>
public bool RemoveAvailableDate(DateOnly date)
{
    var existing = FindAvailableDate(date);
    if (existing is null)
        return false;   // o serviço transforma isso em 404 "Esse dia não está na sua agenda."

    // Qualquer período reservado impede apagar o dia (o chef ainda pode tirar só os períodos livres).
    if (existing.HasBookings)
        throw new InvalidOperationException($"Date {date} has booked periods and cannot be removed.");

    AvailableDates.Remove(existing);
    Touch();
    return true;
}

/// <summary>The day in the agenda, or null.</summary>
public AvailableDate? FindAvailableDate(DateOnly date) =>
    AvailableDates.FirstOrDefault(d => d.Date == date);
```

Por que `AvailableDates.Remove` apaga a linha no banco? Porque a ligação entre perfil e dia é obrigatória (todo dia tem perfil, a chave não aceita null). Quando um dia sai da lista de um perfil carregado, o EF Core entende que ele ficou "órfão" e apaga a linha no `SaveChanges`. Vou conferir isso de verdade no MariaDB no passo 3.

### 3. Por que a regra de "data que já passou" não está aqui

O Domain não sabe que dia é hoje, e é melhor assim: pra saber, ele precisaria do relógio e do fuso de Brasília. Quem sabe é a Application, com o `TimeProvider` e o `clock.Today()` que o Gabriel fez pra busca. Então essa regra fica no passo 2, junto com a mensagem em português. Isso também deixa o seeder do Gabriel livre pra criar datas passadas na conta de teste "Tiago, só datas passadas".

### 4. Por que a trava do período reservado fica no `AvailableDate.SetPeriods`

É o lugar mais seguro: qualquer código que mude os períodos de um dia passa por ali. Com a reserva por período, a trava só impede **tirar** um período reservado (os livres continuam mudando), e o seeder das contas de teste sempre mantém os reservados na lista, então a subida da API em desenvolvimento não é afetada.

## Testes deste passo

Arquivo: `backend/tests/ChefExpress.UnitTests/Domain/ProfessionalProfileTests.cs` (o mesmo da tarefa 6, ganha testes novos)

```csharp
private static readonly DateOnly Day = new(2026, 12, 20);

// Dia novo entra na agenda com os períodos pedidos.
[Fact]
public void Set_available_date_adds_a_new_day()
{
    var profile = NewProfile();

    var day = profile.SetAvailableDate(Day, DayPeriods.Morning | DayPeriods.Evening);

    Assert.Equal(DayPeriods.Morning | DayPeriods.Evening, day.Periods);
    Assert.Single(profile.AvailableDates);
}

// Mandar o mesmo dia de novo troca os períodos, sem criar outro registro.
[Fact]
public void Set_available_date_changes_the_periods_of_an_existing_day()
{
    var profile = NewProfile();
    profile.SetAvailableDate(Day, DayPeriods.All);

    profile.SetAvailableDate(Day, DayPeriods.Afternoon);

    Assert.Equal(DayPeriods.Afternoon, Assert.Single(profile.AvailableDates).Periods);
}

[Fact]
public void Set_available_date_rejects_no_period() =>
    Assert.Throws<ArgumentException>(() => NewProfile().SetAvailableDate(Day, DayPeriods.None));

// Manhã reservada: a tarde (livre) pode sair, a manhã não.
[Fact]
public void Free_periods_of_a_day_with_a_booking_can_change_but_the_booked_one_stays()
{
    var profile = NewProfile();
    profile.SetAvailableDate(Day, DayPeriods.All).Book(DayPeriods.Morning);

    profile.SetAvailableDate(Day, DayPeriods.Morning | DayPeriods.Evening);   // tira a tarde, que estava livre

    var day = profile.FindAvailableDate(Day)!;
    Assert.Equal((DayPeriods.Morning | DayPeriods.Evening, DayPeriods.Evening), (day.Periods, day.FreePeriods));
    Assert.Throws<InvalidOperationException>(() => profile.SetAvailableDate(Day, DayPeriods.Evening)); // tiraria a manhã
    Assert.Equal(DayPeriods.Morning | DayPeriods.Evening, day.Periods);
}

[Fact]
public void Remove_available_date_takes_the_day_out()
{
    var profile = NewProfile();
    profile.SetAvailableDate(Day, DayPeriods.All);

    Assert.True(profile.RemoveAvailableDate(Day));
    Assert.Empty(profile.AvailableDates);
}

[Fact]
public void Removing_a_day_that_is_not_in_the_agenda_returns_false() =>
    Assert.False(NewProfile().RemoveAvailableDate(Day));

// Dia com período reservado: não sai da agenda.
[Fact]
public void Day_with_a_booked_period_cannot_be_removed()
{
    var profile = NewProfile();
    profile.SetAvailableDate(Day, DayPeriods.All).Book(DayPeriods.Evening);

    Assert.Throws<InvalidOperationException>(() => profile.RemoveAvailableDate(Day));
    Assert.Single(profile.AvailableDates);
}
```

## Decisões deste passo

- O desenho das rotas está aprovado: data na rota, um PUT pra adicionar e alterar, períodos como lista.
- A agenda pode ser aberta até **6 meses** pra frente (hoje + 6 meses). Fica na validação do passo 2.
- Por enquanto, uma data por vez. A rota de vários dias de uma vez fica pra quando a tela da tarefa 8 precisar.
