using ShipNDip.Domain.Common;

namespace ShipNDip.Domain.Entities;

public class Review : BaseEntity
{
    public const int MinRating = 1;
    public const int MaxRating = 5;

    private Review() { }

    public Review(int productId, string userId, string authorName, int rating, string title, string comment)
    {
        if (rating is < MinRating or > MaxRating)
            throw new DomainException($"Rating must be between {MinRating} and {MaxRating}.");

        ProductId = productId;
        UserId = Guard.NotEmpty(userId, nameof(UserId));
        AuthorName = Guard.NotEmpty(authorName, nameof(AuthorName));
        Rating = rating;
        Title = Guard.NotEmpty(title, nameof(Title));
        Comment = Guard.NotEmpty(comment, nameof(Comment));
        IsApproved = true;
    }

    public int ProductId { get; private set; }
    public Product? Product { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public string AuthorName { get; private set; } = string.Empty;
    public int Rating { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Comment { get; private set; } = string.Empty;

    /// <summary>Reviews are visible by default; an admin can hide inappropriate ones.</summary>
    public bool IsApproved { get; private set; }

    public void SetApproval(bool isApproved)
    {
        IsApproved = isApproved;
        MarkUpdated();
    }
}
