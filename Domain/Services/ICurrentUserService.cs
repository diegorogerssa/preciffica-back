namespace Domain.Services;

public interface ICurrentUserService
{
    int AccountId { get; }
    bool IsAuthenticated { get; }
}
