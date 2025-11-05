using Microsoft.EntityFrameworkCore;
using ProductOrderAPI.Application.Interfaces;
using ProductOrderAPI.Domain.Entities;

namespace ProductOrderAPI.Infrastructure.Persistence.Repositories;

public class InventoryRepository : Repository<Inventory>, IInventoryRepository
{
    public InventoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Inventory?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(i => i.ProductId == productId, cancellationToken);
    }

    public async Task<List<Inventory>> GetByProductIdsAsync(List<Guid> productIds, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Where(i => productIds.Contains(i.ProductId))
            .ToListAsync(cancellationToken);
    }
}
