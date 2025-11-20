using MC.Basic.Application.Models.Authentication;
using MC.Basic.Application.Models.DataModel;
using MC.Basic.Domains.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MC.Basic.Application.Contracts.Infrasructure
{
    public interface IAuthenticationService
    {
        Task<ApiResponse<User>> AuthenticateUser(string Email, string Password);
        Task<User?> CreateAdminUser(string firstName, string lastName, string email, string password);
        Task<User?> GetUserByToken(string token);
        Task<ApiResponse<User>> ValidateToken(string token);
        Task<ApiResponse<User>> UpdateUserPassword(ApiRequest<UpdatePasswordRequest> request);
        Task<ApiResponse<User>> ForgotUserPassword(ApiRequest<ForgetPasswordRequest> request);
        Task<ApiResponse<User>> LogInAsOrgenisation(int Id);
        Task<ApiResponse<string>> SendResetTokenToUser(string email);
        Task<ApiResponse<User>> ResetUserPassword(ResetPasswordDto request);
        Task<ApiResponse<User>> SetInitialPassword(SetInitialPasswordDto request);
        Task<ApiResponse<string>> SendPasswordSetupLink(string email, string userName, string origin);
        Task<IActionResult> GetUserById(int id);
        string generateSetupToken(User user);

        //Task ForgotUserPassword(ApiRequest<ForgotPasswordRequest> request);
        // TODO
        //Task <string> updateJwtToken(ApiRequest<long> request);
    }
}
