using Microsoft.Extensions.Configuration;
using Razorpay.Api;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using MC.Basic.Application.Models.Razorpay;

namespace MC.Basic.Infrastructure.Razorpay
{
    public class PaymentService
    {
        private readonly string _key;
        private readonly string _secret;

        public PaymentService(IConfiguration config)
        {
            _key = config["Razorpay:Key"] ?? throw new ArgumentNullException("Razorpay:Key not found");
            _secret = config["Razorpay:Secret"] ?? throw new ArgumentNullException("Razorpay:Secret not found");
        }

        public RazorpayOrderResponse CreateOrder(decimal amount)
        {
            if (amount < 1)  // Razorpay minimum is ₹1
                throw new ArgumentException("Amount must be at least 1 INR.");

            RazorpayClient client = new RazorpayClient(_key, _secret);

            var options = new Dictionary<string, object>
    {
        { "amount", amount * 100 }, // Razorpay requires paise
        { "currency", "INR" },
        { "receipt", "rcpt_" + Guid.NewGuid().ToString("N").Substring(0, 10) },
        { "payment_capture", 1 }
    };

            Order order = client.Order.Create(options);

            return new RazorpayOrderResponse
            {
                OrderId = order["id"].ToString(),
                Key = _key,
                Amount = amount,
                Currency = "INR"
            };
        }


        public bool VerifyPayment(string orderId, string paymentId, string signature)
        {
            string payload = orderId + "|" + paymentId;

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            string generatedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();

            return generatedSignature == signature;
        }
    }
}
