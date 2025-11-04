namespace ProductOrderAPI.DTOs
{
    public class CreateOrderRequestDTO
    {
        public Guid ItemID { get; set; }
        public decimal Quontity { get; set; }
    }
}
