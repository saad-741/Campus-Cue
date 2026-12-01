using CampusCue.Data;
using CampusCue.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusCue.Extensions;

public static class UserManagerExtensions
{
    public static async Task<ApplicationUser?> FindByStudentIdAsync(
        this UserManager<ApplicationUser> userManager,
        string studentId)
    {
        return await userManager.Users
            .FirstOrDefaultAsync(u => u.StudentId == studentId);
    }
}
