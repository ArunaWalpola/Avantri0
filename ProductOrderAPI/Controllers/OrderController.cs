using Microsoft.AspNetCore.Mvc;
using ProductOrderAPI.DTOs;
using ProductOrderAPI.Services;

namespace ProductOrderAPI.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class OrderController : ControllerBase
    {
        private readonly ILogger<OrderController> _logger;
        private readonly IOrderService _orderService;

        public OrderController(
            ILogger<OrderController> logger,
            IOrderService orderService)
        {
            _logger = logger;
            _orderService = orderService;
        }

        [HttpGet(Name = "Create")]
        public IActionResult Create(CreateOrderRequestDTO dto)
        {
            //TODO: Request Validation

            var createOrder = _orderService.CreateOrder(dto);

            return Ok(createOrder);
        }
    }
}
