using ChefExpress.Application.Common;

namespace ChefExpress.Application.Orders;

public static class OrderErrors
{
    /// <summary>Also for orders of other people: nobody finds out an order exists by trying ids.</summary>
    public static readonly Error NotFound = new("Order.NotFound", "Pedido não encontrado.", ErrorType.NotFound);

    public static readonly Error PeriodNotFree = new(
        "Order.PeriodNotFree", "Esse período não está mais livre. Escolha outro.", ErrorType.Conflict);

    /// <summary>Task 15: another client paid for this period between the screen loading and the payment.</summary>
    public static readonly Error PeriodTaken = new(
        "Order.PeriodTaken", "Outro cliente acabou de reservar esse período. Nada foi cobrado.", ErrorType.Conflict);

    public static readonly Error Duplicate = new(
        "Order.Duplicate", "Você já tem um pedido aberto com esse profissional pra esse dia e período.", ErrorType.Conflict);

    public static readonly Error Expired = new("Order.Expired", "A data desse pedido já passou.", ErrorType.Conflict);

    public static readonly Error Closed = new("Order.Closed", "Esse pedido já foi encerrado.", ErrorType.Conflict);

    public static readonly Error ClientsOnly = new(
        "Order.ClientsOnly", "Só clientes fazem pedidos.", ErrorType.Forbidden);

    public static Error ClientOnly(string action) =>
        new("Order.ClientOnly", $"Só o cliente do pedido pode {action}.", ErrorType.Forbidden);

    public static Error ProfessionalOnly(string action) =>
        new("Order.ProfessionalOnly", $"Só o profissional do pedido pode {action}.", ErrorType.Forbidden);

    public static Error InvalidStatus(string message) => new("Order.InvalidStatus", message, ErrorType.Conflict);
}
