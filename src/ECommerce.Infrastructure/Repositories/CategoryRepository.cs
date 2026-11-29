using ECommerce.Core.Entities;
using ECommerce.Core.Interfaces;
using ECommerce.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Repositories;

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken = default) =>
        Set.AnyAsync(c => c.Name == name && (excludeId == null || c.Id != excludeId), cancellationToken);

    public Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken = default) =>
        Context.Products.AnyAsync(p => p.CategoryId == categoryId, cancellationToken);
}
