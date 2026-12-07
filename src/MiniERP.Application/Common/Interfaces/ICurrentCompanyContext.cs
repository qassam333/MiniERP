namespace MiniERP.Application.Common.Interfaces;

public interface ICurrentCompanyContext
{
    long? CompanyId { get; }
    string? DataAreaId { get; }
    bool HasCompany { get; }
}
