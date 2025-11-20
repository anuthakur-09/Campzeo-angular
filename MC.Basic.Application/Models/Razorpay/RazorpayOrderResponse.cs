namespace MC.Basic.Application.Models.Razorpay
{
    public class RazorpayOrderResponse
    {
        public string OrderId { get; set; }
        public string Key { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
    }
}
