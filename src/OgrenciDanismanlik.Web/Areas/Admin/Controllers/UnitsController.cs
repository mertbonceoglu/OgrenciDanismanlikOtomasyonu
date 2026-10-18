using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class UnitsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var units = await db.Units
            .Include(u => u.Parent)
            .OrderBy(u => u.Type).ThenBy(u => u.Name)
            .ToListAsync();

        return View(units);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateDepartment(string name, string code, int facultyId)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
        {
            TempData["Error"] = "Bölüm adı ve kodu zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var exists = await db.Units.AnyAsync(u => u.Code == code.Trim().ToUpper());
        if (exists)
        {
            TempData["Error"] = $"'{code}' koduna sahip bir bölüm zaten kayıtlı.";
            return RedirectToAction(nameof(Index));
        }

        var dept = new Unit
        {
            Name = name.Trim(),
            Code = code.Trim().ToUpper(),
            Type = UnitType.Department,
            ParentId = facultyId,
            IsActive = true
        };

        db.Units.Add(dept);
        await db.SaveChangesAsync();

        TempData["Success"] = $"'{dept.Name}' ({dept.Code}) bölümü birim ağacına eklendi.";
        return RedirectToAction(nameof(Index));
    }
}
