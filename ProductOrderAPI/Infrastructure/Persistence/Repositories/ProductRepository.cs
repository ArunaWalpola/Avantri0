using Microsoft.EntityFrameworkCore;
using ProductOrderAPI.Application.Interfaces;
using ProductOrderAPI.Domain.Entities;

namespace ProductOrderAPI.Infrastructure.Persistence.Repositories;

public class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Product?> GetByIdWithInventoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(p => p.Sku == sku, cancellationToken);
    }

    public async Task<List<Product>> GetProductsByIdsAsync(List<Guid> ids, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }
}
