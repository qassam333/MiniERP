using MiniERP.Application.Common.Interfaces;

namespace MiniERP.Infrastructure.Services;

public sealed class SystemDateTime : IDateTime
{
    public DateTime UtcNow => DateTime.UtcNow;
}
