namespace MiniERP.Application.Common.Interfaces;

public interface ICurrentUserContext
{
    string? UserId { get; }
    string? UserName { get; }
    bool IsAuthenticated { get; }
    bool IsInRole(string role);
}
