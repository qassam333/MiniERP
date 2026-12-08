using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Workflow;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class WorkflowDefinitionsController : Controller
{
    private readonly MiniErpDbContext _db; private readonly ICompanyContextService _ctx;
    public WorkflowDefinitionsController(MiniErpDbContext db, ICompanyContextService ctx) { _db = db; _ctx = ctx; }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowManage)]
    public async Task<IActionResult> Index()
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var rows = await _db.WorkflowDefinitions.Where(x => x.CompanyId == cid.Value).OrderBy(x => x.DocumentType).ThenBy(x => x.Name)
            .Select(x => new WorkflowDefinitionRowViewModel { RecId = x.RecId, Name = x.Name, DocumentType = x.DocumentType, Description = x.Description, IsActive = x.IsActive, StepCount = _db.WorkflowSteps.Count(s => s.WorkflowDefinitionId == x.RecId) }).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowManage)]
    public IActionResult Create() => View("Edit", new WorkflowDefinitionEditViewModel());

    [Authorize(Policy = "Permission:" + Permissions.WorkflowManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkflowDefinitionEditViewModel model)
    {
        var cid = _ctx.CompanyId; var da = _ctx.DataAreaId; if (!cid.HasValue || da is null) return RedirectToAction("Select", "Company");
        if (string.IsNullOrWhiteSpace(model.Name)) ModelState.AddModelError(nameof(model.Name), "Name is required.");
        if (string.IsNullOrWhiteSpace(model.DocumentType)) ModelState.AddModelError(nameof(model.DocumentType), "Document type is required.");
        if (string.IsNullOrWhiteSpace(model.ApproverRole)) ModelState.AddModelError(nameof(model.ApproverRole), "Approver role is required.");
        if (!ModelState.IsValid) return View("Edit", model);
        var def = new WorkflowDefinition(cid.Value, da, model.Name, model.DocumentType, model.Description);
        if (!model.IsActive) def.Update(model.Name, model.DocumentType, model.Description, false);
        _db.WorkflowDefinitions.Add(def);
        await _db.SaveChangesAsync();
        _db.WorkflowSteps.Add(new WorkflowStep(def.RecId, 1, "Approval", model.ApproverRole, WorkflowStepType.Approval));
        await _db.SaveChangesAsync();
        TempData["Success"] = "Workflow definition created."; return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var d = await _db.WorkflowDefinitions.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (d is null) return NotFound();
        var step = await _db.WorkflowSteps.Where(x => x.WorkflowDefinitionId == id).OrderBy(x => x.Sequence).FirstOrDefaultAsync();
        return View(new WorkflowDefinitionEditViewModel { RecId = d.RecId, Name = d.Name, DocumentType = d.DocumentType, Description = d.Description, IsActive = d.IsActive, ApproverRole = step?.ApproverRole ?? "Administrator" });
    }

    [Authorize(Policy = "Permission:" + Permissions.WorkflowManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, WorkflowDefinitionEditViewModel model)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var d = await _db.WorkflowDefinitions.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (d is null) return NotFound();
        if (string.IsNullOrWhiteSpace(model.Name)) ModelState.AddModelError(nameof(model.Name), "Name is required.");
        if (string.IsNullOrWhiteSpace(model.DocumentType)) ModelState.AddModelError(nameof(model.DocumentType), "Document type is required.");
        if (string.IsNullOrWhiteSpace(model.ApproverRole)) ModelState.AddModelError(nameof(model.ApproverRole), "Approver role is required.");
        if (!ModelState.IsValid) { model.RecId = id; return View(model); }
        d.Update(model.Name, model.DocumentType, model.Description, model.IsActive);
        var step = await _db.WorkflowSteps.Where(x => x.WorkflowDefinitionId == id).OrderBy(x => x.Sequence).FirstOrDefaultAsync();
        if (step is null) _db.WorkflowSteps.Add(new WorkflowStep(id, 1, "Approval", model.ApproverRole, WorkflowStepType.Approval));
        else { _db.WorkflowSteps.Remove(step); _db.WorkflowSteps.Add(new WorkflowStep(id, 1, "Approval", model.ApproverRole, WorkflowStepType.Approval)); }
        await _db.SaveChangesAsync();
        TempData["Success"] = "Workflow definition updated."; return RedirectToAction(nameof(Index));
    }
}
