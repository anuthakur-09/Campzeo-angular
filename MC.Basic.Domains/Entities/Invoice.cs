using MC.Basic.Domains.Common;
using MC.Basic.Domains.Entities;
using System;

public class Invoice : AuditableEntity
{
    public long Id { get; set; }

    public long SubscriptionId { get; set; }
    public Subscription Subscription { get; set; }

    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }

    public string Status { get; set; }

    public decimal Amount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal Balance { get; set; }

    public string Currency { get; set; }
    public string Description { get; set; }
    public string InvoiceNumber { get; set; }
    public string PaymentMethod { get; set; }
    public string TaxInformation { get; set; }
    public byte[]? PdfBytes { get; set; }

    // Organisation / creator
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime? PaidDate { get; set; }

    public string OrganisationName => Subscription?.Organisation?.Name ?? CreatedBy;
    public static string GenerateInvoiceNumber()
    {
        return $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}";
    }
}
