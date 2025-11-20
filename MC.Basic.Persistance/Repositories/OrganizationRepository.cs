using MC.Basic.Application.Contracts.Persistance;
using MC.Basic.Domains.Entities;
using Microsoft.EntityFrameworkCore;
using OpenAI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Persistance.Repositories
{
    public class OrganizationRepository : BaseRepository<Organisation>, IOrganisationRepository
    {
        public OrganizationRepository(BasicDbContext dbContext) : base(dbContext) { }
        public async Task<Organisation> CreateOrUpdate(Organisation organisation)
        {
            var dbOrganisation = await GetRecordWithIncludes(org => org.OrganisationPlatform ,org => org.Id == organisation.Id);
            if(dbOrganisation == null)
            {
                dbOrganisation = await CreateAsync(organisation);
            }
            else
            {
                dbOrganisation.Id = organisation.Id;
                dbOrganisation.CreatedBy = organisation.CreatedBy;
                dbOrganisation.LastModifiedBy = organisation.LastModifiedBy;
                dbOrganisation.CreatedDate = organisation.CreatedDate;
                dbOrganisation.LastModifiedDate = organisation.LastModifiedDate;
                dbOrganisation.Name = organisation.Name;
                dbOrganisation.Phone = organisation.Phone;
                dbOrganisation.Email = organisation.Email;
                dbOrganisation.Address = organisation.Address;
                dbOrganisation.City = organisation.City;
                dbOrganisation.State = organisation.State;
                dbOrganisation.Country = organisation.Country;
                dbOrganisation.PostalCode = organisation.PostalCode;
                dbOrganisation.TaxNumber = organisation.TaxNumber;
                if(dbOrganisation.OrganisationPlatform != null && organisation.OrganisationPlatform != null)
                {
                    foreach(var platform in organisation.OrganisationPlatform)
                    {
                        var existingPlatform = dbOrganisation.OrganisationPlatform
                            .FirstOrDefault(p => p.Platform == platform.Platform);

                        if(existingPlatform == null)
                        {
                            dbOrganisation.OrganisationPlatform.Add(platform);
                        }
                        else
                        {
                            existingPlatform.Platform = platform.Platform;
                        }
                    }

                    var platformsToRemove = dbOrganisation.OrganisationPlatform
                        .Where(p => !organisation.OrganisationPlatform.Any(op => op.Platform == p.Platform))
                        .ToList();

                    foreach(var platformToRemove in platformsToRemove)
                    {
                        dbOrganisation.OrganisationPlatform.Remove(platformToRemove);
                    }
                }

                dbOrganisation = await UpdateAsync(dbOrganisation);
            }
            return dbOrganisation;
        }
        //public async Task<Organisation> ApproveOrganisation(long enquiryId)
        //{
        //    // 1. Fetch enquiry from the right table
        //    var enquiry = await _dbContext.Enquiries
        //        .FirstOrDefaultAsync(e => e.Id == enquiryId);

        //    if (enquiry == null)
        //        throw new Exception("Enquiry not found.");

        //    // 2. Map enquiry → Organisation
        //    var organisation = new Organisation
        //    {
        //        Name = enquiry.OrganisationName,   // use OrganisationName, not Name
        //        Email = enquiry.Email,
        //        Phone = enquiry.Moblie,           // your Enquiry entity uses Moblie, not Phone
        //        Address = enquiry.Address,
        //        City = enquiry.City,
        //        State = enquiry.State,
        //        PostalCode = enquiry.PostalCode,
        //        CreatedDate = DateTime.UtcNow,
        //        // Add other fields if needed
        //        // IsApproved = true   <-- if you have this property
        //    };

        //    // 3. Insert into Organisations table
        //    _dbContext.Organizations.Add(organisation);
        //    await _dbContext.SaveChangesAsync();

        //    return organisation;
        //}

        public async Task<Organisation> ApproveOrganisation(long organisationId)
        {
            // 1. Fetch organisation directly
            var organisation = await _dbContext.Organizations
                .FirstOrDefaultAsync(o => o.Id == organisationId);

            if (organisation == null)
                throw new Exception("Organisation not found.");

            // 2. Approve organisation
            organisation.IsApproved = true;   

            _dbContext.Organizations.Update(organisation);
            await _dbContext.SaveChangesAsync();

            return organisation;
        }



        public async Task<Organisation> SuspendOrRecoverOrganisation(long id)
        {
            var dbOrganisation = await GetQuariable().Include(o => o.Users).SingleOrDefaultAsync(org => org.Id == id);
            if(dbOrganisation != null)
            {
                dbOrganisation.IsDeleted = !dbOrganisation.IsDeleted;
                if (!dbOrganisation.IsDeleted)
                {
                    dbOrganisation.IsApproved = true;
                    if (dbOrganisation.Users != null)
                    {
                        foreach (var user in dbOrganisation.Users)
                        {
                            user.IsApproved = true;
                        }
                    }
                }
                else
                {
                    dbOrganisation.IsApproved = false;
                    if (dbOrganisation.Users != null)
                    {
                        foreach (var user in dbOrganisation.Users)
                        {
                            user.IsApproved = false;
                        }
                    }
                }
                dbOrganisation = await UpdateAsync(dbOrganisation);
                return dbOrganisation;
            }
            else
            {
                throw new Exception("Invalid Organisation");
            }
        }


        public Task<bool> IsOrganizationNameUnique(string? name)
        {
            var matches = _dbContext.Organizations.Any(e => e.Name == name);
            return Task.FromResult(matches);
        }
        public async Task<User> CreateOrganisationUser(Organisation dbOrganisation, string password)
        {
            // Check if user already exists for this organisation
            var existingUser = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.OrganisationId == dbOrganisation.Id);

            if (existingUser != null)
            {
                // Update approval status or password if needed
                existingUser.IsApproved = dbOrganisation.IsApproved;
                if (!string.IsNullOrEmpty(password))
                    existingUser.Password = password;

                await _dbContext.SaveChangesAsync();
                return existingUser;
            }

            // Otherwise, create new user
            var dbUser = new User
            {
                Email = dbOrganisation.Email,
                Password = password,
                IsApproved = dbOrganisation.IsApproved,
                OrganisationId = dbOrganisation.Id
            };
            _dbContext.Users.Add(dbUser);
            await _dbContext.SaveChangesAsync();
            return dbUser;
        }


        public async Task<Organisation> GetOrganisationByOrganisationId(long orgId)
        {
            try
            {
                var dbOrganisation = await GetRecordWithIncludes(org => org.OrganisationPlatform, org => org.Id == orgId && !org.IsDeleted);
                if (dbOrganisation == null)
                {
                    throw new Exception("Invalid Organisation");
                }
                return dbOrganisation;
            }
            catch(Exception ex)
            {
                throw;
            }
        }

        public async Task<IReadOnlyList<Organisation>> SearchOrganisationsAsync(string searchText, int maxResults)
        {
            return await GetQuariable()
                .Where(o => !o.IsDeleted && EF.Functions.Like(o.Name, $"%{searchText}%"))
                .OrderBy(o => o.Name)
                .Take(maxResults)
                .ToListAsync();
        }

    }
}
