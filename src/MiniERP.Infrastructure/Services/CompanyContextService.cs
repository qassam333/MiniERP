using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Infrastructure.Services;

public interface ICompanyContextService : ICurrentCompanyContext
{
    Task<bool> SetActiveCompanyAsync(long companyId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CompanyOption>> GetAccessibleCompaniesAsync(CancellationToken cancellationToken = default);
    Task<CompanyOption?> GetActiveCompanyAsync(CancellationToken cancellationToken = default);
}

public sealed record CompanyOption(long CompanyId, string DataAreaId, string Name, bool IsDefault);

public sealed class CompanyContextService : ICompanyContextService
{
    public const string CompanySessionKey = "MiniERP.ActiveCompanyId";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly MiniErpDbContext _db;

    public CompanyContextService(IHttpContextAccessor httpContextAccessor, MiniErpDbContext db)
    {
        _httpContextAccessor = httpContextAccessor;
        _db = db;
    }

    public long? CompanyId => GetSessionCompanyId();
    public string? DataAreaId => _httpContextAccessor.HttpContext?.Items["MiniERP.ActiveDataAreaId"] as string;
    public bool HasCompany => CompanyId.HasValue;

    public async Task<IReadOnlyList<CompanyOption>> GetAccessibleCompaniesAsync(CancellationToken cancellationToken = default)
    {
        var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Array.Empty<CompanyOption>();

        return await _db.UserCompanies
            .Where(uc => uc.UserId == userId)
            .Join(_db.Companies, uc => uc.CompanyId, c => c.RecId, (uc, c) => new { uc, c })
            .Where(x => x.c.IsActive)
            .OrderBy(x => x.c.DataAreaId)
            .Select(x => new CompanyOption(x.c.RecId, x.c.DataAreaId, x.c.Name, x.uc.IsDefault))
            .ToListAsync(cancellationToken);
    }

    public async Task<CompanyOption?> GetActiveCompanyAsync(CancellationToken cancellationToken = default)
    {
        var id = CompanyId;
        if (!id.HasValue) return null;
        var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return null;

        return await _db.UserCompanies
            .Where(uc => uc.UserId == userId && uc.CompanyId == id.Value)
            .Join(_db.Companies, uc => uc.CompanyId, c => c.RecId, (uc, c) => new CompanyOption(c.RecId, c.DataAreaId, c.Name, uc.IsDefault))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> SetActiveCompanyAsync(long companyId, CancellationToken cancellationToken = default)
    {
        var userId = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return false;

        var allowed = await _db.UserCompanies.AnyAsync(x => x.UserId == userId && x.CompanyId == companyId, cancellationToken);
        if (!allowed) return false;

        _httpContextAccessor.HttpContext?.Session.SetString(CompanySessionKey, companyId.ToString(CultureInfo.InvariantCulture));
        return true;
    }

    private long? GetSessionCompanyId()
    {
        var ctx = _httpContextAccessor.HttpContext;
        var raw = ctx?.Session.GetString(CompanySessionKey);
        if (long.TryParse(raw, CultureInfo.InvariantCulture, out var id)) return id;
        return null;
    }
}
