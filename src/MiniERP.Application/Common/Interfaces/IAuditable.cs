using MiniERP.Domain.Common;

namespace MiniERP.Application.Common.Interfaces;

public interface IAuditable
{
    void SetCreated(string? userId, DateTime utcNow);
    void SetModified(string? userId, DateTime utcNow);
}
