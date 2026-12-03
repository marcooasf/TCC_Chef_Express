# Tarefas 13 e 14, parte 2: as rotas (tarefa 13)

Decisões que valem pra esta parte (do `plano.md`): `actions` calculado pela API; bloqueio do pedido repetido (mesmo cliente, chef, dia e período); perfil incompleto não recebe pedido; cada lado vê só a própria taxa.

## Arquivos

| Camada | Arquivo | O que tem |
|---|---|---|
| Application | `Orders/OrderDtos.cs` | Corpos das rotas, respostas e o enum `OrderAction` |
| Application | `Orders/OrderErrors.cs` | Os erros com código estável e mensagem em português |
| Application | `Orders/OrderValidator.cs` | Validação dos formulários, por campo |
| Application | `Orders/IOrderService.cs` e `OrderService.cs` | O caso de uso de cada rota |
| Application | `Abstractions/Persistence/IOrderRepository.cs` | O que o service pede do banco |
| Infrastructure | `Persistence/Repositories/OrderRepository.cs` | As consultas no EF Core |
| Infrastructure | `ProfessionalProfileRepository.GetWithAgendaByIdAsync` | O perfil pelo id público, com a agenda (pra conferir o período livre) |
| Api | `Controllers/OrdersController.cs` | As rotas em `api/orders` |

Sem migration: as tabelas da tarefa 12 já tinham tudo.

## As rotas

| Rota | Quem | Respostas |
|---|---|---|
| `POST /api/orders` | Cliente | 201, 400, 403 (não é cliente), 404 (profissional), 409 (período ocupado ou pedido repetido) |
| `GET /api/orders` | Os dois | 200 |
| `GET /api/orders/service-fee` | Os dois | 200 (a taxa do meu lado) |
| `GET /api/orders/{id}` | Os dois do pedido | 200, 404 |
| `GET /api/orders/{id}/messages` | Os dois do pedido | 200, 404 |
| `POST /api/orders/{id}/messages` | Os dois do pedido | 201, 400, 404, 409 (encerrado) |
| `POST /api/orders/{id}/proposals` | Profissional do pedido | 201, 400, 403, 404, 409 |
| `POST /api/orders/{id}/proposal/accept` | Cliente do pedido | 200, 403, 404, 409 |
| `POST /api/orders/{id}/proposal/reject` | Cliente do pedido | 200, 403, 404, 409 |
| `POST /api/orders/{id}/decline` | Profissional do pedido | 200, 400, 403, 404, 409 |
| `POST /api/orders/{id}/cancel` | Cliente do pedido | 200, 400, 403, 404, 409 |

Sem rota de pagar (tarefa 15). A resposta do pedido já traz `"Pay"` em `actions` quando o cliente pode pagar.

## O service

O ponto principal: **as regras de status continuam só no `Order`** (tarefa 12). O service confere antes, com os `Can...`, pra responder com um erro em português em vez de deixar o Domain lançar exceção. Todas as ações seguem o mesmo caminho:

```csharp
/// Find the order, check the side (client or professional), the date and the status, then change it and save.
private async Task<Result<OrderResponse>> ChangeAsync(
    Guid userId, Guid orderId, bool asClient, string action, Func<Order, Error?> check, Action<Order> change,
    DateOnly today, CancellationToken cancellationToken, bool checkExpired = true)
{
    var order = await FindAsync(userId, orderId, cancellationToken);
    if (order is null)
        return OrderErrors.NotFound;                       // também pra pedido de outra pessoa

    var isClient = order.ClientId == userId;
    if (asClient && !isClient)
        return OrderErrors.ClientOnly(action);             // 403 "Só o cliente do pedido pode aceitar a proposta."
    if (!asClient && isClient)
        return OrderErrors.ProfessionalOnly(action);
    if (order.IsClosed)
        return OrderErrors.Closed;                         // 409 "Esse pedido já foi encerrado."
    if (checkExpired && order.IsExpired(today))
        return OrderErrors.Expired;                        // 409 "A data desse pedido já passou."
    if (check(order) is { } error)
        return error;                                      // a mensagem própria de cada ação

    change(order);                                         // o método do Order (SendProposal, AcceptProposal, ...)
    await unitOfWork.SaveChangesAsync(cancellationToken);
    return OrderResponse.From(order, userId, today);
}
```

Recusar e cancelar passam `checkExpired: false`: dá pra limpar da lista um pedido que passou da data (decisão da tarefa 12).

### Enviar proposta

```csharp
// As taxas e a regra usada são calculadas agora e ficam na proposta (README, "Taxa de serviço").
var price = request.ServicePrice!.Value;
order.SendProposal(request.Hours!.Value, request.Ingredients!, price, feeRule.Calculate(price), today);
```

### Criar o pedido

```csharp
var client = await users.GetByIdAsync(userId, cancellationToken);
if (client is not { Role: UserRole.Client })
    return OrderErrors.ClientsOnly;

// Mesmo critério da busca: perfil incompleto não recebe pedido.
var professional = await profiles.GetWithAgendaByIdAsync(request.ProfessionalId!.Value, today, cancellationToken);
if (professional is not { IsComplete: true })
    return ProfessionalErrors.NotFound;

if (!Order.IsFree(professional, date, period))          // reserva por período: só o período precisa estar livre
    return OrderErrors.PeriodNotFree;
if (await orders.HasOpenOrderAsync(client.Id, professional.Id, date, period, cancellationToken))
    return OrderErrors.Duplicate;                       // outro cliente pode pedir o mesmo período; quem pagar primeiro leva
```

## O que cada lado vê

### A proposta: cada um só a própria taxa

```csharp
public static ProposalResponse From(OrderProposal p, bool forClient) => new(
    p.Id, p.Hours, p.Ingredients, p.ServicePrice,
    forClient ? p.ClientFee : null,          // o cliente: taxa e total
    forClient ? p.ClientTotal : null,
    forClient ? null : p.ProfessionalFee,    // o chef: taxa e quanto recebe
    forClient ? null : p.ProfessionalNet,
    p.Status, p.SentAt, p.RespondedAt);
```

O número do outro lado nem sai da API: não basta esconder na tela.

A prévia (`GET /api/orders/service-fee`) segue a mesma ideia e devolve só o percentual e o mínimo do lado de quem pergunta.

### As ações: o Angular não repete as regras

```csharp
public static IReadOnlyList<OrderAction> ActionsFor(Order order, bool forClient, DateOnly today)
{
    var actions = new List<OrderAction>();
    if (!order.IsClosed) actions.Add(OrderAction.SendMessage);

    if (forClient)
    {
        if (order.CanAnswerProposal(today)) actions.AddRange([OrderAction.AcceptProposal, OrderAction.RejectProposal]);
        if (order.CanPay(today)) actions.Add(OrderAction.Pay);             // tarefa 15
        if (order.CanComplete) actions.Add(OrderAction.Complete);          // tarefa 16
        if (order.CanCancel) actions.Add(OrderAction.Cancel);
    }
    else
    {
        if (order.CanSendProposal(today)) actions.Add(OrderAction.SendProposal);
        if (order.CanMarkDelivered(today)) actions.Add(OrderAction.MarkDelivered);   // tarefa 16
        if (order.CanDecline) actions.Add(OrderAction.Decline);
    }
    return actions;
}
```

`Pay`, `MarkDelivered` e `Complete` já entram na lista pras tarefas 15 e 16 do Gabriel: a tela mostra o botão quando a ação aparece, e ele só liga a rota.

## Validação (400, por campo, em português)

| Campo | Mensagens |
|---|---|
| `date` | "Escolha o dia.", "Essa data já passou...", "Escolha um dia até dd/MM/yyyy." (a mesma janela de 6 meses da agenda) |
| `period` | "Escolha o período (manhã, tarde ou noite)." (um só) |
| `serviceType`, `serviceMode` | "Escolha o tipo de serviço.", "Escolha a modalidade." |
| `guestCount` | "Informe quantas pessoas.", "O número de pessoas deve ser de 1 a 500." |
| `description` | Obrigatória, até 2000 |
| `hours` | "As horas devem ser de 0,5 a 24, em meias horas (por exemplo, 4 ou 4,5)." |
| `ingredients` | Obrigatório, até 2000 |
| `servicePrice` | "O valor do serviço deve ser maior que a taxa mínima do profissional (R$ 5,00).", até R$ 1.000.000,00, no máximo centavos |
| `text` (mensagem) | "Escreva uma mensagem.", até 2000 |
| `reason` | Opcional, até 500 |

O "R$ 5,00" é montado na mão, e não com a cultura pt-BR do .NET, porque a formatação da cultura depende de como o servidor está configurado (no Docker pode vir diferente).

## Testes

`OrderServiceTests` (14 testes, com fakes, sem banco): criar e os dois verem na lista; formulário inválido com todos os erros; período ocupado e pedido repetido (outro cliente pode); Profissional não cria e perfil incompleto não recebe; pessoa de fora recebe 404 em tudo; conversa até o pedido encerrar; proposta com cada lado vendo só a própria taxa; validação da proposta; cada ação só de um lado (403); recusar proposta, mandar outra, aceitar, e as `actions` em cada passo; ação fora de hora com mensagem; pedido vencido não anda mas pode ser cancelado; motivo de recusa e cancelamento; a prévia da taxa de cada lado.

## Teste de verdade (API e MariaDB, com as contas de teste)

1. A Carla pede à Ana (201); pedir de novo o mesmo dia e período dá 409; o Diego pedir o mesmo dia e período dá 201.
2. O Bruno tenta abrir o pedido da Carla: 404.
3. A conversa grava e volta em ordem.
4. A Carla tentar mandar proposta: 403. A Ana propor R$ 5: 400 com a mensagem da taxa mínima.
5. A Ana propõe R$ 150: ela vê taxa de R$ 7,50 e recebe R$ 142,50 (sem os números da Carla); a Carla vê taxa de R$ 10 e total de R$ 160 (sem os da Ana).
6. A Carla recusa, a Ana manda R$ 400, a Carla aceita: "Aguardando pagamento", com `Pay` nas ações dela e só `SendMessage` nas da Ana. A Ana tentar recusar depois disso: 409 com a mensagem.
7. No banco, as duas propostas guardam as taxas e a regra usada (0,0500 e os mínimos de R$ 10,00 e R$ 5,00).
