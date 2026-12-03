using ChefExpress.Domain.Common;

namespace ChefExpress.Domain.Orders;

/// <summary>A message in the order's conversation (story 6). Created by <see cref="Order.AddMessage"/>.</summary>
public sealed class OrderMessage : Entity
{
    public const int TextMaxLength = 2000;

    public Guid OrderId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Text { get; private set; } = null!;
    public DateTime SentAt { get; private set; }

    private OrderMessage() { } // EF Core

    internal OrderMessage(Guid orderId, Guid authorId, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        text = text.Trim();
        if (text.Length > TextMaxLength)
            throw new ArgumentException($"A message has at most {TextMaxLength} characters.", nameof(text));

        OrderId = orderId;
        AuthorId = authorId;
        Text = text;
        SentAt = DateTime.UtcNow;
    }
}
