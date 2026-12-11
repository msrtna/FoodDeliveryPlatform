namespace Ordering.Application.Abstractions.Identity;

public interface ICurrentUserService
{
    Guid UserId { get; }

    Task<string> GetPhoneNumberAsync(
        CancellationToken cancellationToken);
}