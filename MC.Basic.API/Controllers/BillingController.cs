using MC.Basic.API.Helpers;
using MC.Basic.Application.Contracts.Infrasructure;
using Microsoft.AspNetCore.Mvc;
using System.Net;

[ApiController]
[Route("api/[controller]")]
public class BillingController : ControllerBase
{
    private readonly IBillingService _billingService;

    public BillingController(IBillingService billingService)
    {
        _billingService = billingService;
    }

    #region--------Plans--------
    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans()
    {
        var plans = await _billingService.GetPlans();
        return Ok(plans);
    }
    #endregion
    #region -------- Subscriptions --------
    [HttpPost("subscriptions")]
    public async Task<IActionResult> CreateSubscription(long orgId, long planId)
    {
        var sub = await _billingService.CreateSubscriptionAsync(orgId, planId);
        return Ok(sub);
    }

    [HttpPut("subscriptions/{id}/renew")]
    public async Task<IActionResult> RenewSubscription(long id)
    {
        var sub = await _billingService.RenewSubscriptionAsync(id);
        return Ok(sub);
    }

    [HttpPut("subscriptions/{id}/cancel")]
    public async Task<IActionResult> CancelSubscription(long id)
    {
        await _billingService.CancelSubscriptionAsync(id);
        return NoContent();
    }
    #endregion

    #region -------- Invoices --------
    [HttpGet("invoices")]
    public async Task<IActionResult> GetAllInvoices()
    {
        var invoices = await _billingService.GetAllInvoicesAsync();
        return Ok(invoices);
    }


    [HttpPost("invoices/{subscriptionId}/generate")]
    public async Task<IActionResult> GenerateInvoice(long subscriptionId, [FromQuery] decimal paidAmount)
    {
        var invoice = await _billingService.GenerateInvoiceAsync(subscriptionId, paidAmount);
        return Ok(invoice);
    }


    [HttpPut("invoices/{id}/pay")]
    public async Task<IActionResult> PayInvoice(long id, [FromBody] string paymentMethod)
    {
        await _billingService.MarkInvoiceAsPaidAsync(id, paymentMethod);
        return NoContent();
    }

    [HttpGet("invoices/org/{orgId}")]
    public async Task<IActionResult> GetInvoicesByOrg(long orgId)
    {
        var invoices = await _billingService.GetInvoicesByOrgAsync(orgId);
        return Ok(invoices);
    }

    #region -------- Trial Subscriptions --------

    // Start a free trial
    [HttpPost("subscriptions/trial")]
    public async Task<IActionResult> StartTrial(long orgId, long planId)
    {
        try
        {
            var trial = await _billingService.StartTrialAsync(orgId, planId);
            return Ok(trial);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("subscriptions/trial/{subscriptionId}/upgrade/{planId}")]
    public async Task<IActionResult> UpgradeTrial(long subscriptionId, long planId)
    {
        try
        {
            var subscription = await _billingService.UpgradeTrialToPaidAsync(subscriptionId, planId);
            return Ok(subscription);
        }
        catch (Exception ex)
        {
            return BadRequest(ex.Message);
        }
    }


    [HttpGet("subscriptions/trial/org/{orgId}")]
    public async Task<IActionResult> GetActiveTrial(long orgId)
    {
        var trial = await _billingService.GetActiveTrialAsync(orgId);
        if (trial == null) return NotFound("No active trial found.");
        return Ok(trial);
    }


    [HttpGet("subscriptions/status/{orgId}")]
    public async Task<IActionResult> GetSubscriptionStatus(long orgId)
    {
        var today = DateTime.UtcNow.Date;
        var subscription = await _billingService.GetLatestSubscriptionAsync(orgId);

        if (subscription == null)
            return Ok(new { status = "NoPlan", isActive = false });

        if (subscription.IsTrial)
        {
            var daysLeft = (subscription.TrialEndDate?.Date - today)?.Days ?? 0;
            return Ok(new { isTrial = true, isActive = subscription.Status != "Expired", daysLeft, subscriptionId = subscription.Id, canUpgrade = daysLeft > 0 });
        }
        else
        {
            var daysLeft = (subscription.EndDate?.Date - today)?.Days ?? 0;
            var inGrace = daysLeft > 0 && daysLeft <= 7; // 7-day grace period
            return Ok(new { isTrial = false, isActive = subscription.Status == "Active", daysLeft, inGrace, subscriptionId = subscription.Id });
        }
    }


    #endregion

    #endregion
}
