using MC.Basic.Domains.Entities;

namespace MC.Basic.Application.Contracts.Infrasructure
{
    public interface IBillingService
    {
        Task<Subscription> CreateSubscriptionAsync(long orgId, long planId);
        Task<Subscription> RenewSubscriptionAsync(long subscriptionId, bool isAutoRenew = false);
        Task CancelSubscriptionAsync(long subscriptionId);
        Task<Invoice> GenerateInvoiceAsync(long subscriptionId, decimal paidAmount);
        Task MarkInvoiceAsPaidAsync(long invoiceId, string paymentMethod);
        Task<List<Invoice>> GetInvoicesByOrgAsync(long orgId);
        Task<List<Plan>> GetPlans();
        Task SendInvoiceWithSetupLink(long subscriptionId, string email, string fullName,string tempPassword,string frontendUrl,decimal amount);
        Task<IEnumerable<Invoice>> GetAllInvoicesAsync();
        Task<Subscription> StartTrialAsync(long orgId, long planId);     
        Task<Subscription?> GetActiveTrialAsync(long orgId);
        Task<Subscription?> GetLatestSubscriptionAsync(long orgId);
        Task<Subscription> UpgradeTrialToPaidAsync(long subscriptionId, long planId);
    }
}
