# Tarefa 12, passo 2: o pedido no Domain

> **Atualizado com a reserva por período** ([`docs/reserva-por-periodo/plano.md`](../reserva-por-periodo/plano.md)): o pagamento reserva só o período do pedido (manhã, tarde ou noite), e não mais o dia inteiro. O texto e o código abaixo já estão com a regra nova.

Base: branch `marco/pedidos`. O passo 1 (status e tabelas) está aprovado, com as decisões registradas no fim dele.

## O que entra neste passo

Uma pasta nova `backend/src/ChefExpress.Domain/Orders/`, do mesmo jeito que `Professionals/` e `Users/`:

| Arquivo | O que é |
|---|---|
| `OrderStatus.cs` | Os 8 status do passo 1 |
| `ServiceType.cs` | `WeeklyMeals` (marmitas da semana) ou `Event` (festa ou evento) |
| `ServiceMode.cs` | `CookOnly` (o chef só cozinha) ou `FullService` (leva ingredientes e utensílios) |
| `ProposalStatus.cs` | `Pending`, `Accepted`, `Rejected` ou `Closed` |
| `ProposalFees.cs` | As taxas calculadas e a regra usada (o cálculo em si é da tarefa 13) |
| `Order.cs` | O pedido, com os métodos que mudam o status |
| `OrderProposal.cs` | Uma proposta do chef |
| `OrderMessage.cs` | Uma mensagem da conversa |

Sem banco ainda: as tabelas e a migration são o passo 3.

## 1. Os enums

```csharp
public enum OrderStatus
{
    AwaitingProposal, // Aguardando proposta
    ProposalSent,     // Proposta enviada
    AwaitingPayment,  // Aguardando pagamento
    Confirmed,        // Confirmado: pago e com o período reservado
    Delivered,        // Realizado, aguardando o cliente
    Completed,        // Concluído (final)
    Declined,         // Recusado pelo profissional (final)
    Cancelled,        // Cancelado (final)
}

public enum ServiceType { WeeklyMeals, Event }

public enum ServiceMode { CookOnly, FullService }

public enum ProposalStatus
{
    Pending,  // esperando o cliente
    Accepted,
    Rejected, // o cliente recusou
    Closed,   // o pedido foi recusado ou cancelado com a proposta ainda em aberto
}
```

`Closed` não estava no passo 1. Ele resolve um caso que a tabela de status deixava solto: o chef recusa (ou o cliente cancela) com uma proposta `Pending` no pedido. Ela não foi aceita nem recusada pelo cliente; foi encerrada junto com o pedido. Sem esse valor, a proposta ficaria `Pending` pra sempre num pedido já fechado.

## 2. As taxas guardadas na proposta

```csharp
/// <summary>
/// Fees worked out when the proposal is sent, and the rule used (README, "Taxa de serviço").
/// Kept in the proposal so a later change in the configuration does not change proposals already sent.
/// The calculation itself is task 13.
/// </summary>
public sealed record ProposalFees(
    decimal ClientFee,
    decimal ProfessionalFee,
    decimal ClientFeePercent,
    decimal ClientFeeMinimum,
    decimal ProfessionalFeePercent,
    decimal ProfessionalFeeMinimum);
```

Assim o passo 2 não precisa saber calcular a taxa: a tarefa 13 calcula (com os números da configuração) e entrega pronto.

## 3. O pedido

Arquivo: `Order.cs`. Mesma ideia do `ProfessionalProfile`: tudo com `private set`, e cada mudança passa por um método que confere a regra. Os métodos lançam exceção quando a mudança não é permitida, porque isso é **erro de programação**. Nas tarefas 13, 15 e 16, os services conferem antes (com `CanX`) e devolvem um erro em português (400 ou 409), igual fiz na agenda com o período reservado.

### Criar

```csharp
public const int DescriptionMaxLength = 2000;
public const int MaxGuests = 500;
public const int CloseReasonMaxLength = 500;

/// <summary>
/// A client asks a professional for a free day and period (story 5).
/// The professional's agenda must be loaded: that period of the day has to be offered and not booked.
/// </summary>
public static Order Create(
    User client, ProfessionalProfile professional, DateOnly date, DayPeriods period,
    ServiceType serviceType, ServiceMode serviceMode, int guestCount, string description, DateOnly today)
{
    if (client.Role != UserRole.Client)
        throw new ArgumentException("Only clients can place orders.", nameof(client));
    if (date < today)
        throw new ArgumentOutOfRangeException(nameof(date), date, "The date has passed.");

    // Um período só: o pedido é pra manhã, tarde ou noite.
    if (period is not (DayPeriods.Morning or DayPeriods.Afternoon or DayPeriods.Evening))
        throw new ArgumentException("Choose a single period.", nameof(period));

    // História 5: só nos períodos livres do chef. A reserva é por período: com a manhã reservada,
    // a tarde e a noite do mesmo dia continuam livres.
    if (!IsFree(professional, date, period))
        throw new InvalidOperationException($"The professional is not free on {date} ({period}).");

    if (guestCount is < 1 or > MaxGuests)
        throw new ArgumentOutOfRangeException(nameof(guestCount), guestCount, $"Between 1 and {MaxGuests} guests.");
    ArgumentException.ThrowIfNullOrWhiteSpace(description);
    description = description.Trim();
    if (description.Length > DescriptionMaxLength)
        throw new ArgumentException($"At most {DescriptionMaxLength} characters.", nameof(description));
    // (ServiceType e ServiceMode também são conferidos com Enum.IsDefined)

    var now = DateTime.UtcNow;
    return new Order
    {
        ClientId = client.Id, Client = client,
        ProfessionalProfileId = professional.Id, Professional = professional,
        Date = date, Period = period, ServiceType = serviceType, ServiceMode = serviceMode,
        GuestCount = guestCount, Description = description,
        Status = OrderStatus.AwaitingProposal, CreatedAt = now, UpdatedAt = now,
    };
}
```

Por que o "hoje" entra como parâmetro? O Domain continua sem relógio: quem chama (o service da tarefa 13) passa o `clock.Today()` no horário de Brasília, igual à busca e à agenda. E nos testes dá pra fixar o dia.

### Mudar o status

Cada método confere o status atual. Os três primeiros também conferem se a data já passou (decisão 2 do passo 1):

```csharp
/// <summary>Open statuses whose date has passed: nothing can move forward any more.</summary>
public bool IsExpired(DateOnly today) =>
    Date < today && Status is OrderStatus.AwaitingProposal or OrderStatus.ProposalSent or OrderStatus.AwaitingPayment;

public OrderProposal? CurrentProposal => Proposals.FirstOrDefault(p => p.Status == ProposalStatus.Pending);

// Tarefa 13: o chef manda uma proposta.
public OrderProposal SendProposal(decimal hours, string ingredients, decimal servicePrice, ProposalFees fees, DateOnly today)
{
    EnsureStatus(OrderStatus.AwaitingProposal);
    EnsureNotExpired(today);
    var proposal = new OrderProposal(Id, hours, ingredients, servicePrice, fees);  // confere horas, valor e textos
    Proposals.Add(proposal);
    SetStatus(OrderStatus.ProposalSent);
    return proposal;
}

// Tarefa 13: o cliente aceita ou recusa a proposta em aberto.
public void AcceptProposal(DateOnly today)
{
    EnsureStatus(OrderStatus.ProposalSent);
    EnsureNotExpired(today);
    CurrentProposal!.Accept();
    SetStatus(OrderStatus.AwaitingPayment);
}

public void RejectProposal()
{
    EnsureStatus(OrderStatus.ProposalSent);
    CurrentProposal!.Reject();
    SetStatus(OrderStatus.AwaitingProposal); // o chef pode mandar outra
}

// Tarefa 15: pagamento simulado. Reserva só o período do pedido na agenda do chef.
public void ConfirmPayment(AvailableDate day, DateOnly today)
{
    EnsureStatus(OrderStatus.AwaitingPayment);
    EnsureNotExpired(today);
    if (day.ProfessionalProfileId != ProfessionalProfileId || day.Date != Date)
        throw new ArgumentException("This is not the day of the order.", nameof(day));
    day.Book(Period);         // lança erro se esse período já estiver reservado
    SetStatus(OrderStatus.Confirmed);
}

// Tarefa 15: mesmo chef, mesmo dia e mesmo período. Só um deles pode ser pago; depois do pagamento,
// o service cancela os outros pedidos abertos que "competem" com o pago.
public bool CompetesWith(Order other) =>
    other.Id != Id && other.ProfessionalProfileId == ProfessionalProfileId && other.Date == Date && other.Period == Period;

/// <summary>The day is in the professional's agenda and that period is offered and not booked.</summary>
public static bool IsFree(ProfessionalProfile professional, DateOnly date, DayPeriods period) =>
    professional.FindAvailableDate(date) is { } day && day.FreePeriods.HasFlag(period);

// Tarefa 16: o chef marca como realizado, a partir do dia do pedido.
public void MarkDelivered(DateOnly today)
{
    EnsureStatus(OrderStatus.Confirmed);
    if (today < Date)
        throw new InvalidOperationException("The service day has not come yet.");
    SetStatus(OrderStatus.Delivered);
}

// Tarefa 16: o cliente confirma.
public void Complete()
{
    EnsureStatus(OrderStatus.Delivered);
    SetStatus(OrderStatus.Completed);
}

// Tarefa 13: o chef recusa, com proposta enviada ou não.
public void Decline(string? reason) => Close(OrderStatus.Declined, reason, OrderStatus.AwaitingProposal, OrderStatus.ProposalSent);

// Tarefa 13: o cliente desiste antes de pagar. Tarefa 15: cancelamento automático quando outro cliente pagou o mesmo
// dia e período (o service passa o motivo, ex.: "Outro cliente reservou esse período.").
public void Cancel(string? reason) => Close(OrderStatus.Cancelled, reason,
    OrderStatus.AwaitingProposal, OrderStatus.ProposalSent, OrderStatus.AwaitingPayment);

private void Close(OrderStatus status, string? reason, params OrderStatus[] allowed)
{
    EnsureStatus(allowed);
    CurrentProposal?.Close();   // proposta em aberto vira Closed
    CloseReason = Normalize(reason, CloseReasonMaxLength);  // opcional; espaços viram null
    SetStatus(status);
}
```

E as versões "pode?", que os services usam pra devolver o erro certo antes de chamar o método:

```csharp
public bool CanSendProposal(DateOnly today) => Status == OrderStatus.AwaitingProposal && !IsExpired(today);
public bool CanAcceptOrRejectProposal(DateOnly today) => Status == OrderStatus.ProposalSent && !IsExpired(today);
public bool CanPay(DateOnly today) => Status == OrderStatus.AwaitingPayment && !IsExpired(today);
public bool CanMarkDelivered(DateOnly today) => Status == OrderStatus.Confirmed && today >= Date;
public bool CanComplete => Status == OrderStatus.Delivered;
public bool CanDecline => Status is OrderStatus.AwaitingProposal or OrderStatus.ProposalSent;
public bool CanCancel => Status is OrderStatus.AwaitingProposal or OrderStatus.ProposalSent or OrderStatus.AwaitingPayment;
public bool IsClosed => Status is OrderStatus.Completed or OrderStatus.Declined or OrderStatus.Cancelled;
```

`RejectProposal` não confere a data de propósito: recusar uma proposta de um pedido vencido não faz mal (só volta pra `AwaitingProposal`, que também já está vencido).

### Mensagens

```csharp
public const int MessageMaxLength = 2000;

/// <summary>Only the client and the professional of the order write, and only while it is open (story 6).</summary>
public OrderMessage AddMessage(Guid authorId, string text)
{
    if (!IsParticipant(authorId))
        throw new InvalidOperationException("Only the client and the professional of the order can write.");
    if (IsClosed)
        throw new InvalidOperationException("The order is closed.");

    var message = new OrderMessage(Id, authorId, text);  // confere texto vazio e tamanho
    Messages.Add(message);
    Touch();   // UpdatedAt: a lista "meus pedidos" mostra primeiro os com novidade
    return message;
}

/// <summary>True for the client and for the professional's user (the professional must be loaded).</summary>
public bool IsParticipant(Guid userId) => userId == ClientId || userId == Professional.UserId;
```

O `IsParticipant` também vai servir na tarefa 13 pra conferir quem pode ver o pedido.

## 4. A proposta e a mensagem

Classes pequenas, com construtor `internal` (só o `Order` cria, igual ao `AvailableDate` do Gabriel, que só o perfil cria):

```csharp
public sealed class OrderProposal : Entity
{
    public const decimal MaxHours = 24;
    public const int IngredientsMaxLength = 2000;

    public Guid OrderId { get; private set; }
    public decimal Hours { get; private set; }
    public string Ingredients { get; private set; } = null!;
    public decimal ServicePrice { get; private set; }
    public decimal ClientFee { get; private set; }
    public decimal ProfessionalFee { get; private set; }
    public decimal ClientFeePercent { get; private set; }
    // ... os outros 3 números da regra
    public ProposalStatus Status { get; private set; }
    public DateTime SentAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }

    // O que o cliente paga e o que o chef recebe: contas simples, sem coluna no banco.
    public decimal ClientTotal => ServicePrice + ClientFee;
    public decimal ProfessionalNet => ServicePrice - ProfessionalFee;

    internal OrderProposal(Guid orderId, decimal hours, string ingredients, decimal servicePrice, ProposalFees fees)
    {
        // horas de 0,5 a 24, em meias horas; valor maior que zero; ingredientes obrigatório e até 2000 caracteres;
        // taxas não negativas e a do profissional não maior que o valor do serviço.
        ...
    }

    internal void Accept() { EnsurePending(); Status = ProposalStatus.Accepted; RespondedAt = DateTime.UtcNow; }
    internal void Reject() { EnsurePending(); Status = ProposalStatus.Rejected; RespondedAt = DateTime.UtcNow; }
    internal void Close()  { EnsurePending(); Status = ProposalStatus.Closed;   RespondedAt = DateTime.UtcNow; }
}

public sealed class OrderMessage : Entity
{
    public Guid OrderId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Text { get; private set; } = null!;
    public DateTime SentAt { get; private set; }

    internal OrderMessage(Guid orderId, Guid authorId, string text) { ... texto obrigatório, até 2000, sem espaços nas pontas ... }
}
```

Horas em meias horas (4 ou 4,5, mas não 4,3) porque é como o chef pensa o tempo de trabalho, e cabe na coluna `decimal(4,1)` do passo 1.

## Testes deste passo

Arquivo novo: `backend/tests/ChefExpress.UnitTests/Domain/OrderTests.cs`. Sem banco: cria um cliente, um chef com alguns dias na agenda e um "hoje" fixo.

| Teste | O que confere |
|---|---|
| `Create_starts_awaiting_proposal` | Pedido novo com os dados certos e status `AwaitingProposal` |
| `Create_requires_a_free_day_and_period` | Dia fora da agenda, período não oferecido e período reservado dão erro; outro período do mesmo dia continua podendo |
| `Create_rejects_past_date_several_periods_and_bad_guest_count` | Data passada, "manhã e noite" juntos, 0 e 501 pessoas |
| `Only_clients_place_orders` | Um Profissional não cria pedido |
| `Full_flow_reaches_completed` | Proposta, aceite, pagamento (reserva só o período do pedido), realizado e concluído |
| `Rejected_proposal_goes_back_and_a_new_one_can_be_sent` | Recusar volta pra `AwaitingProposal`, a recusada fica `Rejected`, a nova fica `Pending` |
| `Decline_and_cancel_close_the_open_proposal` | Recusar ou cancelar com proposta em aberto deixa a proposta `Closed` |
| `Wrong_status_is_refused` | Exemplos: aceitar sem proposta, pagar sem aceitar, concluir sem realizado, cancelar depois de pagar |
| `Expired_order_cannot_move_forward` | Data passada: não aceita proposta, aceite nem pagamento; cancelar ainda pode |
| `Cannot_mark_delivered_before_the_day` | Realizado só a partir do dia do pedido |
| `Pay_books_the_day_and_refuses_a_day_already_booked` | Dois pedidos no mesmo período: o segundo pagamento dá erro |
| `Orders_for_different_periods_of_the_same_day_can_both_be_paid` | Tarde e noite do mesmo dia: os dois pagam, e o dia fica todo reservado |
| `Only_orders_for_the_same_day_and_period_compete` | `CompetesWith` só junta pedidos do mesmo dia e período |
| `Only_participants_write_while_open` | Cliente e chef escrevem; outra pessoa não; pedido fechado não aceita mensagem |
| `Proposal_values_are_checked` | Horas 0, 4,3 e 25; valor 0; ingredientes vazio |

## Decisões deste passo

- A proposta tem o status `Closed` pra quando o pedido é recusado ou cancelado com ela em aberto.
- Horas da proposta de 0,5 a 24, em meias horas.
- Os métodos lançam exceção quando a mudança não é permitida; os services conferem antes com os `Can...`.

Implementado neste passo: 16 testes novos (contando cada caso da teoria das propostas), 184 testes passando no backend, `dotnet format` ok.
