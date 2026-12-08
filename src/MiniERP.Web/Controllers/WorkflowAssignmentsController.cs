using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Workflow;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;
using System.Security.Claims;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class WorkflowAssignmentsController : Controller
{
    private readonly MiniErpDbContext _db; private readonly ICompanyContextService _ctx;
    public WorkflowAssignmentsController(MiniErpDbContext db, ICompanyContextService ctx) { _db = db; _ctx = ctx; }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowApprove)]
    public async Task<IActionResult> Index()
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var rows = await (from a in _db.WorkflowAssignments
                          join d in _db.WorkflowDefinitions on a.WorkflowDefinitionId equals d.RecId
                          where a.CompanyId == cid.Value
                          orderby a.Status == Domain.Enums.WorkflowStatus.Pending ? 0 : 1, a.SubmittedAtUtc descending
                          select new WorkflowAssignmentRowViewModel { RecId = a.RecId, DocumentType = a.DocumentType, DocumentNumber = a.DocumentNumber, WorkflowName = d.Name, Status = a.Status.ToString(), SubmittedAtUtc = a.SubmittedAtUtc, CompletedAtUtc = a.CompletedAtUtc, DecisionByUserId = a.DecisionByUserId, Comments = a.Comments })
            .Take(300).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitPurchaseOrder(long id)
    {
        var cid = _ctx.CompanyId; var da = _ctx.DataAreaId; if (!cid.HasValue || da is null) return RedirectToAction("Select", "Company");
        var po = await _db.PurchaseOrders.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (po is null) return NotFound();
        var def = await _db.WorkflowDefinitions.FirstOrDefaultAsync(x => x.CompanyId == cid.Value && x.IsActive && x.DocumentType == "PurchaseOrder");
        if (def is null) { TempData["Error"] = "No active PurchaseOrder workflow definition."; return RedirectToAction("Details", "PurchaseOrders", new { id }); }
        var existingPending = await _db.WorkflowAssignments.AnyAsync(x => x.CompanyId == cid.Value && x.DocumentType == "PurchaseOrder" && x.DocumentId == po.RecId && x.Status == WorkflowStatus.Pending);
        if (existingPending) { TempData["Error"] = "Purchase order already has a pending workflow assignment."; return RedirectToAction("Details", "PurchaseOrders", new { id }); }
        _db.WorkflowAssignments.Add(new WorkflowAssignment(cid.Value, da, def.RecId, "PurchaseOrder", po.OrderNumber, po.RecId, User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown"));
        await _db.SaveChangesAsync();
        TempData["Success"] = "Purchase order submitted to workflow."; return RedirectToAction("Details", "PurchaseOrders", new { id });
    }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowApprove)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(long id, string? comments)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var a = await _db.WorkflowAssignments.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (a is null) return NotFound();
        try { a.Approve(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown", comments); await _db.SaveChangesAsync(); TempData["Success"] = "Workflow approved."; }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowApprove)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(long id, string? comments)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var a = await _db.WorkflowAssignments.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (a is null) return NotFound();
        try { a.Reject(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown", comments); await _db.SaveChangesAsync(); TempData["Success"] = "Workflow rejected."; }
        catch (Exception ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}
