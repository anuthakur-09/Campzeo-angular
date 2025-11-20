using Hangfire;
using MC.Basic.API.Helpers;
using MC.Basic.Domains.Entities;
using MC.Basic.Infrastructure.HangFire;
using MC.Basic.Persistance;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace MC.Basic.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AdminOnly]
    public class JobSettingsController : ControllerBase
    {
        private readonly BasicDbContext _context;
        private readonly IRecurringJobManager _jobManager;

        public JobSettingsController(BasicDbContext context, IRecurringJobManager jobManager)
        {
            _context = context;
            _jobManager = jobManager;
        }

        [HttpPost("update")]
        public async Task<IActionResult> UpdateJobSetting([FromBody] JobSetting updated)
        {
            try
            {
                var existing = await _context.JobSettings.SingleOrDefaultAsync(x => x.JobId == updated.JobId);
                if (existing == null) return NotFound();

                existing.CronExpression = updated.CronExpression;
                existing.IsEnabled = updated.IsEnabled;

                await _context.SaveChangesAsync();
                Log.Information("Job settings updated successfully for jobId: {JobId} at {Time}", updated.JobId, DateTime.UtcNow);
                return Ok("Updated. Restart app or trigger scheduler reload to apply.");
            }
            catch (Exception ex)
            {
                Log.Error("Error in updating job setting for jobId: {JobId}, error: {Exception} at {Time}", updated.JobId, ex.Message, DateTime.Now);
                return BadRequest(ex.Message);
            }
        }

        [HttpPost("reload")]
        public async Task<IActionResult> ReloadJobs()
        {
            try
            {
                var jobs = await _context.JobSettings.ToListAsync();

                foreach (var job in jobs)
                {
                    if (string.IsNullOrWhiteSpace(job.CronExpression))
                        continue;

                    if (job.IsEnabled)
                    {
                        switch (job.JobId)
                        {
                            case "PlanExpiryReminder":
                                _jobManager.AddOrUpdate<SchedulerService>(
                                    job.JobId,
                                    service => service.CheckPlanExpiries(),
                                    job.CronExpression,
                                    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local }
                                );
                                break;

                            case "CheckTrialExpiryJob": // New trial expiry job
                                _jobManager.AddOrUpdate<SchedulerService>(
                                    job.JobId,
                                    service => service.CheckTrialExpiries(),
                                    job.CronExpression,
                                    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local }
                                );
                                break;

                            case "check-db-job":
                                _jobManager.AddOrUpdate<SchedulerService>(
                                    job.JobId,
                                    service => service.CheckDatabase(),
                                    job.CronExpression,
                                    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local }
                                );
                                break;

                            default:
                                _jobManager.AddOrUpdate<SchedulerService>(
                                    job.JobId,
                                    service => service.CheckDatabase(),
                                    job.CronExpression,
                                    new RecurringJobOptions { TimeZone = TimeZoneInfo.Local }
                                );
                                break;
                        }
                    }
                    else
                    {
                        _jobManager.RemoveIfExists(job.JobId);
                    }
                }

                Log.Information("Jobs reloaded successfully at {Time}", DateTime.UtcNow);
                return Ok("Jobs reloaded from DB and updated in Hangfire.");
            }
            catch (Exception ex)
            {
                Log.Error("Error in reloading jobs error: {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("all")]
        public async Task<IActionResult> GetAllJobs()
        {
            try
            {
                var jobs = await _context.JobSettings.ToListAsync();
                Log.Information("Job fetched successfully at {Time}", DateTime.UtcNow);
                return Ok(jobs);
            }
            catch (Exception ex)
            {
                Log.Error("Error in fetching jobs list error: {Exception} at {Time}", ex.Message, DateTime.Now);
                return BadRequest(ex.Message);
            }
        }
    }
}
