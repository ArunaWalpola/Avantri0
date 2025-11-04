using Microsoft.Extensions.Options;
using ProductOrderAPI.DTOs;

namespace ProductOrderAPI.Services
{
    public interface IInventoryService
    {
        public long GetInventoryCount(Guid itemId);
    }


    public class InventoryService : IInventoryService
    {
        private readonly IOptions<OrderAppSettings> _appsettins;

        public InventoryService(IOptions<OrderAppSettings> appsettins)
        {
            _appsettins = appsettins;
        }


        public long GetInventoryCount(Guid itemId)
        {
            //Check inventory
            

            return 5;//TODO
        }

    }

    
}
