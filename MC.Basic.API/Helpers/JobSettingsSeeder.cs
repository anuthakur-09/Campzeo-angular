using MC.Basic.Domains.Entities;
using MC.Basic.Persistance;
using Microsoft.EntityFrameworkCore;

namespace MC.Basic.API.Helpers
{
    public static class JobSettingsSeeder
    {
        public static async Task SeedAsync(BasicDbContext context)
        {
            var jobSettingsToSeed = new List<JobSetting>
            {
                new JobSetting
                {
                    JobId = "check-db-job",
                    CronExpression = "*/5 * * * *", // every 5 minutes
                    IsEnabled = true
                },
            };

            foreach(var job in jobSettingsToSeed)
            {
                var exists = await context.JobSettings
                    .AnyAsync(j => j.JobId == job.JobId);

                if(!exists)
                {
                    context.JobSettings.Add(job);
                }
            }

            await context.SaveChangesAsync();
        }
    }

}
