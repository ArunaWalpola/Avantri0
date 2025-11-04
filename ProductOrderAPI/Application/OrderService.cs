using Microsoft.Extensions.Options;
using ProductOrderAPI.DTOs;

namespace ProductOrderAPI.Services
{
    public interface IOrderService
    {
        public Guid CreateOrder(CreateOrderRequestDTO createOrderRequestDto);
    }


    public class OrderService : IOrderService
    {
        private readonly IOptions<OrderAppSettings> _appsettins;

        public OrderService(IOptions<OrderAppSettings> appsettins)
        {
            _appsettins = appsettins;
        }


        public Guid CreateOrder(CreateOrderRequestDTO createOrderRequestDto )
        {
            //Pending → Confirmed → Processing → Shipped → Delivered

            //Check inventory


            //Use data access repository 

            //Create oder logic

            //Publish order created event

            return Guid.NewGuid();
        }

    }
}
