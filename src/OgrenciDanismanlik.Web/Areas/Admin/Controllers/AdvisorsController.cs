using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgrenciDanismanlik.Web.Data;
using OgrenciDanismanlik.Web.Entities;

namespace OgrenciDanismanlik.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = nameof(UserRole.Admin))]
public class AdvisorsController(AppDbContext db, IPasswordHasher<User> passwordHasher) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.Departments = await db.Units
            .Where(u => u.Type == UnitType.Department && u.IsActive)
            .OrderBy(u => u.Name)
            .ToListAsync();

        var advisors = await db.Advisors
            .Include(a => a.User)
            .Include(a => a.Department)
            .Include(a => a.Students)
            .OrderBy(a => a.Department.Name).ThenBy(a => a.User.FullName)
            .ToListAsync();

        return View(advisors);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string registryNumber, string title, string fullName, string email, int departmentId, string password)
    {
        if (string.IsNullOrWhiteSpace(registryNumber) || string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "Sicil No, Ad Soyad ve Şifre zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var exists = await db.Users.AnyAsync(u => u.UserName == registryNumber.Trim());
        if (exists)
        {
            TempData["Error"] = $"'{registryNumber}' sicil numarasına sahip bir kullanıcı zaten mevcut.";
            return RedirectToAction(nameof(Index));
        }

        var user = new User
        {
            UserName = registryNumber.Trim(),
            FullName = fullName.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            Role = UserRole.Advisor,
            IsActive = true
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        var advisor = new OgrenciDanismanlik.Web.Entities.Advisor
        {
            User = user,
            RegistryNumber = registryNumber.Trim(),
            Title = string.IsNullOrWhiteSpace(title) ? null : title.Trim(),
            DepartmentId = departmentId
        };

        db.Advisors.Add(advisor);
        await db.SaveChangesAsync();

        TempData["Success"] = $"{advisor.DisplayName} sisteme başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }
}
