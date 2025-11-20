using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.draw;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Domains.Entities;
using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Net;

public class BillingService : IBillingService
{
    private readonly BasicDbContext _context;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IEmailService _emailService;
    private readonly IConfiguration _config;
    private readonly NotificationService _notificationService;
    public BillingService(BasicDbContext context, ISubscriptionRepository subscriptionRepository, IInvoiceRepository invoiceRepository, IEmailService emailService, IConfiguration config, NotificationService notificationService)
    {

        _context = context;
        _subscriptionRepository = subscriptionRepository;
        _invoiceRepository = invoiceRepository;
        _emailService = emailService;
        _config = config;
        _notificationService = notificationService;
    }


    public async Task<Subscription> CreateSubscriptionAsync(long orgId, long planId)
    {
        try
        {
            var plan = await _context.Plans.FindAsync(planId);
            if (plan == null) throw new Exception("Plan not found");

            // Determine end date based on billing cycle (monthly vs annual)
            DateTime endDate;
            if (plan.BillingCycle?.ToLower() == "annual")
            {
                endDate = DateTime.UtcNow.AddYears(1);
            }
            else // default to monthly
            {
                endDate = DateTime.UtcNow.AddMonths(1);
            }

            var subscription = new Subscription
            {
                OrganisationId = orgId,
                Plan = plan,
                StartDate = DateTime.UtcNow,
                EndDate = endDate,           
                RenewalDate = endDate,
                Status = "Active",
                UsageDate = ""
            };

            _context.Subscriptions.Add(subscription);
            await _context.SaveChangesAsync();

            // Create invoice
            var invoiceNumber = (await _invoiceRepository.GetCount(x => x.Id > 0)) + 1;
            var invoice = new Invoice
            {
                SubscriptionId = subscription.Id,
                InvoiceDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(30),
                Status = "Pending",
                Amount = plan.Price,
                TaxAmount = 0,
                DiscountAmount = 0,
                Balance = plan.Price,
                Currency = "INR",
                Description = "Subscription Payment",
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}",
                PaymentMethod = "Online",
                TaxInformation = "",
            };
            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();

            return subscription;
        }
        catch (Exception)
        {
            throw;
        }
    }

    public async Task<Subscription> RenewSubscriptionAsync(long subscriptionId, bool isAutoRenew = false)
    {
        var subscription = await _context.Subscriptions
            .Include(s => s.Plan)
            .Include(s => s.Invoices)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId);

        if (subscription == null)
            throw new Exception("Subscription not found");

        // ✅ Prevent renewing trial subscriptions
        if (subscription.IsTrial)
            throw new Exception("Trial subscriptions cannot be renewed. Upgrade to a paid subscription first.");

        if (subscription.Plan == null)
            throw new Exception("Plan not found for subscription");

        // For manual renew, only allow if plan expired or in grace period
        if (!isAutoRenew && subscription.Status == "Active")
        {
            var today = DateTime.UtcNow.Date;
            var endDate = subscription.EndDate?.Date ?? today;

            if (today <= endDate) // Still active, not in grace
                throw new Exception("Subscription is still active. Manual renewal allowed only in grace period or after expiry.");
        }

        // Create new invoice for renewal
        var invoice = new Invoice
        {
            SubscriptionId = subscription.Id,
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(7),
            Amount = subscription.Plan.Price,
            Status = "Pending",
            Currency = "INR",
            Description = $"{subscription.Plan.Name} Renewal",
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}",
            PaymentMethod = "Online",
            CreatedBy = subscription.Organisation?.Name ?? "System",
            CreatedDate = DateTime.UtcNow,
            LastModifiedDate = DateTime.UtcNow
        };

        _context.Invoices.Add(invoice);

        // Update subscription dates
        var now = DateTime.UtcNow;
        subscription.StartDate = now;
        subscription.EndDate = subscription.Plan.BillingCycle?.ToLower() switch
        {
            "annual" or "yearly" => now.AddYears(1),
            _ => now.AddMonths(1)
        };
        subscription.RenewalDate = subscription.EndDate;
        subscription.Status = "Active";
        subscription.LastModifiedDate = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Send notification
        await _notificationService.SaveNotificationAsync(
            $"Your {subscription.Plan.Name} plan has been {(isAutoRenew ? "automatically" : "manually")} renewed.",
            success: true,
            orgId: subscription.OrganisationId,
            category: "PlanRenewal"
        );

        return subscription;
    }


    public async Task CancelSubscriptionAsync(long subscriptionId)
    {
        var subscription = await _context.Subscriptions.FindAsync(subscriptionId);
        if (subscription == null) throw new Exception("Subscription not found");

        subscription.Status = "Canceled";
        await _context.SaveChangesAsync();
    }

    public async Task<Invoice> GenerateInvoiceAsync(long subscriptionId, decimal paidAmount)
    {
        var subscription = await _context.Subscriptions
       .Include(s => s.Plan)
       .Include(s => s.Organisation)
       .FirstOrDefaultAsync(s => s.Id == subscriptionId);

        if (subscription == null)
            throw new Exception("Subscription not found");


        var invoiceNumber = await _invoiceRepository.GetCount(x => x.Id > 0) + 1;
        var taxAmount = paidAmount * 0.01m;
        var balance = paidAmount + taxAmount;

        var invoice = new Invoice
        {
            Subscription = subscription,
            SubscriptionId = subscription.Id,
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(7),
            Status = "Pending",
            Amount = paidAmount,
            TaxAmount = taxAmount,
            DiscountAmount = 0,
            Balance = balance,
            Currency = "INR",
            Description = $"{subscription.Plan.Name}",
            InvoiceNumber = $"INV-{invoiceNumber:D6}",
            PaymentMethod = "Online",
            TaxInformation = "",
            CreatedBy = subscription.Organisation?.Name ?? "System",   // ✅ Now Org name will show
            CreatedDate = DateTime.UtcNow,
            LastModifiedBy = "System",
            LastModifiedDate = DateTime.UtcNow
        };

        _context.Invoices.Add(invoice);
        await _context.SaveChangesAsync();
        return invoice;
    }
    public async Task MarkInvoiceAsPaidAsync(long invoiceId, string paymentMethod)
    {
        var invoice = await _context.Invoices.FindAsync(invoiceId);
        if (invoice == null) throw new Exception("Invoice not found");

        invoice.Balance = 0;
        invoice.PaymentMethod = paymentMethod;

        await _context.SaveChangesAsync();
    }
    public async Task<List<Invoice>> GetInvoicesByOrgAsync(long orgId)
    {
        return await _context.Invoices
            .Where(i => i.Subscription.OrganisationId == orgId
                     && i.Description != "Subscription Payment")
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync();
    }
    public async Task<List<Plan>> GetPlans()
    {
        return await _context.Plans.ToListAsync();
    }
    public async Task SendInvoiceWithSetupLink(
    long subscriptionId,
    string email,
    string fullName,
    string tempPassword,
    string frontendUrl,
    decimal amount)
    {
        var invoice = await GenerateInvoiceAsync(subscriptionId, amount);
        if (invoice.Description?.Equals("Subscription Payment", StringComparison.OrdinalIgnoreCase) == true)
        {
            return;
        }

        invoice.Balance = amount;
        invoice.Status = "Paid";
        invoice.PaidDate = DateTime.UtcNow;

        _context.Invoices.Update(invoice);
        await _context.SaveChangesAsync();

        invoice.PdfBytes = await GenerateInvoicePdf(invoice);

        string setupUrl = $"{frontendUrl}/auth/setup-password?email={WebUtility.UrlEncode(email)}&tempPassword={WebUtility.UrlEncode(tempPassword)}";

        string subject = "Your Invoice & Account Setup Link";
        string body = $@"
<p>Hi {fullName},</p>
<p>Thank you for your payment of {amount:C}. Your invoice is attached.</p>

<p>Best regards,<br/>Campzeo</p>";

        await _emailService.SendEmailAsync(email, subject, body, invoice.PdfBytes, $"Invoice_{invoice.Id}.pdf");
    }


    public async Task<byte[]> GenerateInvoicePdf(Invoice invoice)
    {
        using var ms = new MemoryStream();
        var doc = new Document(PageSize.A4, 40, 40, 40, 60);
        var writer = PdfWriter.GetInstance(doc, ms);
        doc.Open();

        var brandBlue = new BaseColor(0, 71, 171);
        var brandOrange = new BaseColor(226, 97, 57);

        var whiteFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, BaseColor.WHITE);
        var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, brandBlue);
        var headingFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, BaseColor.BLACK);
        var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10, BaseColor.BLACK);
        var grayFont = FontFactory.GetFont(FontFactory.HELVETICA, 9, BaseColor.GRAY);

        var headerTable = new PdfPTable(1) { WidthPercentage = 100 };
        var headerCell = new PdfPCell(new Phrase("INVOICE", whiteFont))
        {
            BackgroundColor = brandOrange,
            Border = Rectangle.NO_BORDER,
            HorizontalAlignment = Element.ALIGN_CENTER,
            Padding = 12f
        };
        headerTable.AddCell(headerCell);
        doc.Add(headerTable);

        var stripe = new PdfPTable(1) { WidthPercentage = 100, SpacingAfter = 10f };
        stripe.AddCell(new PdfPCell { BackgroundColor = brandOrange, Border = Rectangle.NO_BORDER, FixedHeight = 4f });
        doc.Add(stripe);

        var infoTable = new PdfPTable(2) { WidthPercentage = 100, SpacingAfter = 20f };
        infoTable.SetWidths(new float[] { 1f, 1f });

        var companyInfo = new Paragraph("Campzeo\n228/2 Purani Mandi\nMandi, Himachal Pradesh 175001\nsupport@campzeo.com", normalFont);
        infoTable.AddCell(new PdfPCell(companyInfo)
        {
            Border = Rectangle.NO_BORDER,
            HorizontalAlignment = Element.ALIGN_LEFT,
            PaddingBottom = 10f
        });

        var invoiceInfo = new Paragraph(
            $"Invoice #: {invoice.InvoiceNumber}\nDate: {invoice.InvoiceDate:dd MMM yyyy}\nDue: {invoice.DueDate:dd MMM yyyy}",
            normalFont);
        infoTable.AddCell(new PdfPCell(invoiceInfo)
        {
            Border = Rectangle.NO_BORDER,
            HorizontalAlignment = Element.ALIGN_RIGHT,
            PaddingBottom = 10f
        });

        doc.Add(infoTable);

        var itemsTable = new PdfPTable(4) { WidthPercentage = 100, SpacingBefore = 10f, SpacingAfter = 20f };
        itemsTable.SetWidths(new float[] { 4f, 1f, 2f, 2f });

        void AddHeaderCell(string text)
        {
            itemsTable.AddCell(new PdfPCell(new Phrase(text, headingFont))
            {
                BackgroundColor = brandOrange,
                HorizontalAlignment = Element.ALIGN_CENTER,
                Padding = 6f,
                Phrase = new Phrase(text, FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, BaseColor.WHITE))
            });
        }

        AddHeaderCell("Description");
        AddHeaderCell("Qty");
        AddHeaderCell("Unit Price");
        AddHeaderCell("Total");

        itemsTable.AddCell(new PdfPCell(new Phrase(invoice.Description ?? "-", normalFont)) { Padding = 5f });
        itemsTable.AddCell(new PdfPCell(new Phrase("1", normalFont)) { HorizontalAlignment = Element.ALIGN_CENTER, Padding = 5f });
        itemsTable.AddCell(new PdfPCell(new Phrase($"{invoice.Amount:C}", normalFont)) { HorizontalAlignment = Element.ALIGN_RIGHT, Padding = 5f });
        itemsTable.AddCell(new PdfPCell(new Phrase($"{invoice.Amount:C}", normalFont)) { HorizontalAlignment = Element.ALIGN_RIGHT, Padding = 5f });

        doc.Add(itemsTable);

        var totalsTable = new PdfPTable(2) { WidthPercentage = 45, HorizontalAlignment = Element.ALIGN_RIGHT, SpacingAfter = 30f };
        totalsTable.SetWidths(new float[] { 1f, 1f });

        void AddTotalRow(string label, string value, bool highlight = false)
        {
            var font = highlight ? FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, BaseColor.WHITE) : normalFont;
            var bg = highlight ? brandOrange : BaseColor.WHITE;

            totalsTable.AddCell(new PdfPCell(new Phrase(label, font))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT,
                BackgroundColor = bg,
                Padding = 6f
            });
            totalsTable.AddCell(new PdfPCell(new Phrase(value, font))
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_RIGHT,
                BackgroundColor = bg,
                Padding = 6f
            });
        }

        AddTotalRow("Subtotal:", $"{invoice.Amount:C}");
        AddTotalRow("Discount:", $"{invoice.DiscountAmount:C}");
        AddTotalRow("Balance Due:", $"{invoice.Balance:C}", highlight: true);

        doc.Add(totalsTable);

        var line = new LineSeparator(1f, 100f, brandBlue, Element.ALIGN_CENTER, -2);
        doc.Add(new Chunk(line));
        doc.Add(new Paragraph("\n"));

        var thankYou = new Paragraph("Thank you for your business!", FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, brandOrange))
        {
            Alignment = Element.ALIGN_CENTER,
            SpacingAfter = 15f
        };
        doc.Add(thankYou);

        var footer = new Paragraph($"© {DateTime.UtcNow.Year} Campzeo. All rights reserved.", grayFont)
        {
            Alignment = Element.ALIGN_CENTER
        };
        doc.Add(footer);

        doc.Close();
        return ms.ToArray();
    }

    public async Task<IEnumerable<Invoice>> GetAllInvoicesAsync()
    {
        return await _context.Invoices
            .Where(i => i.Description != "Subscription Payment") // filter out system invoices
            .OrderByDescending(i => i.InvoiceDate)
            .ToListAsync();
    }

    public async Task<Subscription> StartTrialAsync(long orgId, long planId)
    {
        var existingTrial = await _context.Subscriptions
            .FirstOrDefaultAsync(s => s.OrganisationId == orgId && s.IsTrial && s.Status == "Active");

        if (existingTrial != null)
            throw new Exception("An active trial already exists for this organisation.");

        var plan = await _context.Plans.FindAsync(planId);
        if (plan == null) throw new Exception("Plan not found");

        var trialSubscription = new Subscription
        {
            OrganisationId = orgId,
            Plan = plan,
            IsTrial = true,
            TrialStartDate = DateTime.UtcNow,
            TrialEndDate = DateTime.UtcNow.AddDays(15),
            Status = "Active",
            UsageDate = ""
        };

        _context.Subscriptions.Add(trialSubscription);
        await _context.SaveChangesAsync();

        return trialSubscription;
    }

    public async Task<Subscription> UpgradeTrialToPaidAsync(long subscriptionId, long planId)
    {
        var subscription = await _context.Subscriptions
            .Include(s => s.Plan)
            .Include(s => s.Organisation)
            .FirstOrDefaultAsync(s => s.Id == subscriptionId);

        if (subscription == null)
            throw new Exception("Subscription not found");

        if (!subscription.IsTrial)
            throw new Exception("This subscription is not a trial.");

        // Assign chosen plan
        var plan = await _context.Plans.FindAsync(planId); // now works
        if (plan == null)
            throw new Exception("Selected plan not found");

        subscription.PlanId = planId;
        subscription.Plan = plan;

        // Convert trial to paid
        subscription.IsTrial = false;
        subscription.TrialStartDate = null;
        subscription.TrialEndDate = null;
        subscription.StartDate = DateTime.UtcNow;
        subscription.EndDate = plan.BillingCycle?.ToLower() switch
        {
            "annual" or "yearly" => DateTime.UtcNow.AddYears(1),
            _ => DateTime.UtcNow.AddMonths(1)
        };
        subscription.RenewalDate = subscription.EndDate;
        subscription.Status = "Active";

        // Create invoice
        var invoice = new Invoice
        {
            SubscriptionId = subscription.Id,
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(7),
            Amount = plan.Price,
            Status = "Pending",
            Currency = "INR",
            Description = $"{plan.Name} Initial Payment",
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}",
            PaymentMethod = "Online",
            CreatedBy = subscription.Organisation?.Name ?? "System",
            CreatedDate = DateTime.UtcNow,
            LastModifiedDate = DateTime.UtcNow,
            TaxInformation = "",
        };

        _context.Invoices.Add(invoice);

        await _context.SaveChangesAsync();

        subscription.Invoices = new List<Invoice> { invoice };

        return subscription;
    }



    public async Task<Subscription?> GetActiveTrialAsync(long orgId)
    {
        return await _context.Subscriptions
            .FirstOrDefaultAsync(s => s.OrganisationId == orgId && s.IsTrial && (s.Status == "Active" || s.Status == "Trial"));
    }


    public async Task<Subscription?> GetLatestSubscriptionAsync(long orgId)
    {
        // Get latest trial first if active
        var trial = await _context.Subscriptions
            .Where(s => s.OrganisationId == orgId && s.IsTrial && s.Status == "Active")
            .OrderByDescending(s => s.TrialEndDate)
            .FirstOrDefaultAsync();

        if (trial != null) return trial;

        // Else get latest active paid subscription
        var paid = await _context.Subscriptions
            .Where(s => s.OrganisationId == orgId && !s.IsTrial)
            .OrderByDescending(s => s.EndDate)
            .FirstOrDefaultAsync();

        return paid;
    }


}