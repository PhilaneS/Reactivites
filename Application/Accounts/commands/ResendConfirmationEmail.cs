using Application.Core;
using Domain;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Application.Interfaces;
using System.Text;

namespace Application.Accounts.Commands;

public class ResendConfirmationEmail
{
    public class Command : IRequest<Result<Unit>>
    {
        public string? UserId { get; set; }
        public string? Email { get; set; }
    }

    public class Handler(
        UserManager<User> userManager,
        IConfiguration config,
        IEmailService emailService
    ) : IRequestHandler<Command, Result<Unit>>
    {
        public async Task<Result<Unit>> Handle(
            Command request,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.UserId) && string.IsNullOrWhiteSpace(request.Email))
                return Result<Unit>.Failure(
                    "User ID or Email must be provided", 400);

            var user = string.IsNullOrWhiteSpace(request.UserId)
                ? await userManager.FindByEmailAsync(request.Email!)
                : await userManager.FindByIdAsync(request.UserId);

            if (user == null)
                return Result<Unit>.Failure(
                    "User not found", 404);

            if (user.EmailConfirmed)
                return Result<Unit>.Failure(
                    "Email is already confirmed", 400);

            var token = await userManager
                .GenerateEmailConfirmationTokenAsync(user);

            var encodedToken = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(token));

            var confirmEmailUrl =
                $"{config["ClientAppUrl"]?.TrimEnd('/')}/confirm-email" +
                $"?userId={Uri.EscapeDataString(user.Id)}" +
                $"&code={Uri.EscapeDataString(encodedToken)}";

            await emailService.SendConfirmationEmailAsync(
                user.Email!,
                user.DisplayName!,
                confirmEmailUrl);

            return Result<Unit>.Success(Unit.Value);
        }
    }
}