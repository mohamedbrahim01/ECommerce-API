using ECommerce.Application.DTOs.Categories;
using ECommerce.Application.Interfaces;
using ECommerce.Application.Mappings;
using ECommerce.Core.Entities;
using ECommerce.Core.Exceptions;
using ECommerce.Core.Interfaces;

namespace ECommerce.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categories;
    private readonly IUnitOfWork _unitOfWork;

    public CategoryService(ICategoryRepository categories, IUnitOfWork unitOfWork)
    {
        _categories = categories;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categories.ListAsync(cancellationToken);
        return categories.OrderBy(c => c.Name).Select(c => c.ToResponse()).ToList();
    }

    public async Task<CategoryResponse> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken)
                       ?? throw new NotFoundException(nameof(Category), id);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (await _categories.NameExistsAsync(name, null, cancellationToken))
            throw new ConflictException($"A category named '{name}' already exists.");

        var category = new Category { Name = name, Description = request.Description?.Trim() };
        await _categories.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken)
                       ?? throw new NotFoundException(nameof(Category), id);

        var name = request.Name.Trim();
        if (await _categories.NameExistsAsync(name, id, cancellationToken))
            throw new ConflictException($"A category named '{name}' already exists.");

        category.Name = name;
        category.Description = request.Description?.Trim();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return category.ToResponse();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categories.GetByIdAsync(id, cancellationToken)
                       ?? throw new NotFoundException(nameof(Category), id);

        if (await _categories.HasProductsAsync(id, cancellationToken))
            throw new ConflictException("The category cannot be deleted because it still contains products.");

        _categories.Remove(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
