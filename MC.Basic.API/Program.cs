
using Hangfire;
using MC.Basic.API;
using MC.Basic.Application.Contracts.Infrasructure;
using MC.Basic.Application.Models.HangFire;
using MC.Basic.Application.Models.Hubs;
using MC.Basic.Infrastructure.HangFire;
using MC.Basic.Infrastructure.Notifications;
using MC.Basic.Infrastructure.Razorpay;
using MC.Basic.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Hangfire
builder.Services.AddHangfire(config =>
    config.UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddHangfireServer();

// Services
builder.Services.AddScoped<ISchedulerService, SchedulerService>();
builder.Services.AddScoped<SchedulerService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<PaymentService>();

builder.Services.AddSignalR();

// CORS for Angular dev
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200") // Angular dev server
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder
    .ConfigureServices()
    .ConfigurePipeline();

await app.ResetDatabaseAsync();
var hangfireOptions = app.Services.GetRequiredService<IOptions<HangfireJobsOptions>>().Value;

app.UseCors();

app.UseHangfireDashboard();

using (var scope = app.Services.CreateScope())
{
    var jobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
    var db = scope.ServiceProvider.GetRequiredService<BasicDbContext>();

    var jobSettings = await db.JobSettings.ToListAsync();

    foreach (var job in jobSettings)
    {
        if (string.IsNullOrWhiteSpace(job.CronExpression)) continue;

        if (job.IsEnabled)
        {
            switch (job.JobId)
            {
                case "check-db-job":
                    jobManager.AddOrUpdate<SchedulerService>(
                        job.JobId,
                        service => service.CheckDatabase(),
                        job.CronExpression,
                        new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });
                    break;

                //case "PlanExpiryReminder":
                //    jobManager.AddOrUpdate<SchedulerService>(
                //        job.JobId,
                //        service => service.CheckPlanExpiries(),
                //        job.CronExpression,
                //        new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });
                //    break;

                //case "CheckTrialExpiryJob":
                //    jobManager.AddOrUpdate<SchedulerService>(
                //        job.JobId,
                //        service => service.CheckTrialExpiries(),
                //        job.CronExpression,
                //        new RecurringJobOptions { TimeZone = TimeZoneInfo.Local });
                //    break;

                default:
                    Console.WriteLine($"Unknown job '{job.JobId}', skipping...");
                    break;
            }
        }
        else
        {
            jobManager.RemoveIfExists(job.JobId);
        }
    }
}


// Static files
app.UseDefaultFiles();
app.UseStaticFiles();

// SignalR hub
app.MapHub<NotificationHub>("/api/notificationHub");

app.Run();
