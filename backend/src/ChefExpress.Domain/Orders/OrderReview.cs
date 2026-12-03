using ChefExpress.Domain.Common;

namespace ChefExpress.Domain.Orders;

/// <summary>
/// The client's review of a completed order (task 16): a rating from 1 to 5 and an optional comment, shown on the
/// professional's profile. One per order. Created by <see cref="Order.AddReview"/>.
/// </summary>
public sealed class OrderReview : Entity
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int CommentMaxLength = 1000;

    public Guid OrderId { get; private set; }
    /// <summary>Copied from the order, so the profile's average does not need to join the orders.</summary>
    public Guid ProfessionalProfileId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private OrderReview() { } // EF Core

    internal OrderReview(Guid orderId, Guid professionalProfileId, int rating, string? comment)
    {
        if (rating is < MinRating or > MaxRating)
            throw new ArgumentOutOfRangeException(nameof(rating), rating, $"The rating goes from {MinRating} to {MaxRating}.");
        comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (comment is { Length: > CommentMaxLength })
            throw new ArgumentException($"The comment has at most {CommentMaxLength} characters.", nameof(comment));

        OrderId = orderId;
        ProfessionalProfileId = professionalProfileId;
        Rating = rating;
        Comment = comment;
        CreatedAt = DateTime.UtcNow;
    }
}
