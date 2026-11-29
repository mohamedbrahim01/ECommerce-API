namespace ECommerce.Core.Entities;

public class Cart : BaseEntity
{
    /// <summary>Id of the owning user (ASP.NET Core Identity user, see ApplicationUser in Infrastructure).</summary>
    public Guid UserId { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
