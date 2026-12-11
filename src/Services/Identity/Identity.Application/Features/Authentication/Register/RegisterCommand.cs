namespace Identity.Application.Features.Authentication.Register;

public sealed record RegisterCommand(
    string FirstName,
    string LastName,
    string PhoneNumber,
    string Email,
    string Password);