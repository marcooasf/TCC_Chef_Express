using ChefExpress.Api.Extensions;
using ChefExpress.Application.Abstractions.Authentication;
using ChefExpress.Application.Common;
using ChefExpress.Application.Orders;
using ChefExpress.Domain.Users;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChefExpress.Api.Controllers;

/// <summary>
/// Orders, conversation and proposals (task 13). The user always comes from the token; an order of someone else
/// answers 404. Paying (simulated) is task 15.
/// </summary>
[ApiController]
[Route("api/orders")]
[Produces("application/json")]
[Authorize]
public sealed class OrdersController(IOrderService orders) : ControllerBase
{
    /// <summary>Cliente pede a um profissional, num período livre de um dia da agenda dele.</summary>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Client))]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken) =>
        Run(userId => orders.CreateAsync(userId, request, cancellationToken),
            order => CreatedAtAction(nameof(Get), new { id = order.Id }, order));

    /// <summary>Pedidos do usuário logado (como cliente ou como profissional), novidade mais recente primeiro.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> List(CancellationToken cancellationToken) =>
        Run(userId => orders.ListAsync(userId, cancellationToken));

    /// <summary>Taxa do lado de quem pergunta (cliente ou profissional), pra prévia na tela.</summary>
    [HttpGet("service-fee")]
    [ProducesResponseType<ServiceFeeResponse>(StatusCodes.Status200OK)]
    public IActionResult ServiceFee() =>
        User.GetUserRole() is { } role ? Ok(orders.GetServiceFee(role)) : Unauthorized();

    /// <summary>Abre um pedido: dados, propostas (cada lado vê a própria taxa) e as ações permitidas agora.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.GetAsync(userId, id, cancellationToken));

    /// <summary>Conversa do pedido, em ordem.</summary>
    [HttpGet("{id:guid}/messages")]
    [ProducesResponseType<IReadOnlyList<OrderMessageResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Messages(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.GetMessagesAsync(userId, id, cancellationToken));

    /// <summary>Envia uma mensagem (só o cliente e o profissional do pedido, com o pedido aberto).</summary>
    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<OrderMessageResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SendMessage(Guid id, SendMessageRequest request, CancellationToken cancellationToken) =>
        Run(userId => orders.SendMessageAsync(userId, id, request, cancellationToken),
            message => StatusCode(StatusCodes.Status201Created, message));

    /// <summary>O profissional envia a proposta: horas, ingredientes e valor do serviço. As taxas são calculadas e salvas.</summary>
    [HttpPost("{id:guid}/proposals")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SendProposal(Guid id, SendProposalRequest request, CancellationToken cancellationToken) =>
        Run(userId => orders.SendProposalAsync(userId, id, request, cancellationToken),
            order => StatusCode(StatusCodes.Status201Created, order));

    /// <summary>O cliente aceita a proposta em aberto (o pedido fica esperando o pagamento).</summary>
    [HttpPost("{id:guid}/proposal/accept")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> AcceptProposal(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.AcceptProposalAsync(userId, id, cancellationToken));

    /// <summary>O cliente recusa a proposta em aberto; o profissional pode mandar outra.</summary>
    [HttpPost("{id:guid}/proposal/reject")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RejectProposal(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.RejectProposalAsync(userId, id, cancellationToken));

    /// <summary>
    /// Pagamento simulado da proposta aceita (tarefa 15): reserva o período do pedido na agenda do profissional e cancela
    /// os outros pedidos abertos para o mesmo profissional, dia e período. Nenhum valor é cobrado de verdade.
    /// </summary>
    [HttpPost("{id:guid}/pay")]
    [Authorize(Roles = nameof(UserRole.Client))]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Pay(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.PayAsync(userId, id, cancellationToken));

    /// <summary>O profissional marca o serviço como realizado (a partir do dia do pedido) (tarefa 16).</summary>
    [HttpPost("{id:guid}/deliver")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> MarkDelivered(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.MarkDeliveredAsync(userId, id, cancellationToken));

    /// <summary>O cliente confirma que o serviço foi realizado; o pedido fica concluído e a avaliação libera (tarefa 16).</summary>
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken) =>
        Run(userId => orders.CompleteAsync(userId, id, cancellationToken));

    /// <summary>O cliente avalia o pedido concluído: nota de 1 a 5 e comentário opcional, uma vez (tarefa 16).</summary>
    [HttpPost("{id:guid}/review")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Review(Guid id, ReviewRequest request, CancellationToken cancellationToken) =>
        Run(userId => orders.ReviewAsync(userId, id, request, cancellationToken));

    /// <summary>O profissional recusa o pedido (motivo opcional).</summary>
    [HttpPost("{id:guid}/decline")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Decline(Guid id, [FromBody] CloseOrderRequest? request, CancellationToken cancellationToken) =>
        Run(userId => orders.DeclineAsync(userId, id, request, cancellationToken));

    /// <summary>O cliente cancela antes de pagar (motivo opcional).</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Cancel(Guid id, [FromBody] CloseOrderRequest? request, CancellationToken cancellationToken) =>
        Run(userId => orders.CancelAsync(userId, id, request, cancellationToken));

    /// <summary>Same steps in every route: the user from the token, the service, then 200 (or <paramref name="onSuccess"/>) or the error.</summary>
    private async Task<IActionResult> Run<T>(
        Func<Guid, Task<Result<T>>> action, Func<T, IActionResult>? onSuccess = null)
    {
        if (User.GetUserId() is not { } userId)
            return Unauthorized();

        var result = await action(userId);
        if (!result.IsSuccess)
            return this.ToProblem(result.Error);
        return onSuccess is null ? Ok(result.Value) : onSuccess(result.Value);
    }
}
