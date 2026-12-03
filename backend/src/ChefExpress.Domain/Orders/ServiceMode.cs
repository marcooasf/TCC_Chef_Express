namespace ChefExpress.Domain.Orders;

public enum ServiceMode
{
    /// <summary>The professional only cooks; the client provides ingredients and tools.</summary>
    CookOnly,
    /// <summary>The professional brings ingredients and tools.</summary>
    FullService,
}
