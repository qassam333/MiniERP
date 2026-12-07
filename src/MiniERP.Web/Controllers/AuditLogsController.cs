using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.AuditLogsView)]
public sealed class AuditLogsController : Controller
{
    private readonly MiniErpDbContext _db;

    public AuditLogsController(MiniErpDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.AuditLogs
            .OrderByDescending(x => x.OccurredOnUtc)
            .Take(200)
            .Select(x => new AuditLogRowViewModel
            {
                OccurredOnUtc = x.OccurredOnUtc,
                UserName = x.UserName,
                DataAreaId = x.DataAreaId,
                Action = x.Action,
                EntityName = x.EntityName,
                EntityId = x.EntityId
            }).ToListAsync();

        return View(new AuditLogListViewModel { Items = items });
    }
}
