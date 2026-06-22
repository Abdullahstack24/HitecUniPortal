using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Security.Claims; // Needed for Login Cookies
using Microsoft.AspNetCore.Authentication; // Needed for Login Cookies
using HitecUniPortal.Models;

namespace HitecUniPortal.Pages
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public IndexModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty]
        public LoginViewModel LoginData { get; set; } = default!;

        public void OnGet()
        {
            // Initial load
        }

        // --- 1. LOGIN LOGIC ---
        public IActionResult OnPostLogin()
        {
            ModelState.Clear();

            if (!TryValidateModel(LoginData, nameof(LoginData)))
            {
                return Page();
            }

            string connectionString = _configuration.GetConnectionString("DefaultConnection") ?? "";
            bool isValidUser = false;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"SELECT COUNT(1) FROM Users 
                                 WHERE Username = @id 
                                 AND Role = @role 
                                 AND PasswordHash = @pass";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", LoginData.UniversityIdOrEmail ?? "");
                    cmd.Parameters.AddWithValue("@role", LoginData.SelectedRole ?? "");
                    cmd.Parameters.AddWithValue("@pass", LoginData.Password ?? "");

                    int count = Convert.ToInt32(cmd.ExecuteScalar());
                    if (count > 0)
                    {
                        isValidUser = true;
                    }
                }
            }

            if (isValidUser)
            {
                // Issue the security cookie so the Dashboard remembers who logged in
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, LoginData.UniversityIdOrEmail ?? ""),
                    new Claim(ClaimTypes.Name, LoginData.UniversityIdOrEmail ?? ""),
                    new Claim(ClaimTypes.Role, LoginData.SelectedRole ?? "")
                };

                var identity = new ClaimsIdentity(claims, "MyCookieAuth");
                var principal = new ClaimsPrincipal(identity);

                HttpContext.SignInAsync("MyCookieAuth", principal);

                if (LoginData.SelectedRole == "Faculty") return RedirectToPage("/FacultyDashboard");
                if (LoginData.SelectedRole == "Admin") return RedirectToPage("/AdminDashboard");
                if (LoginData.SelectedRole == "Finance") return RedirectToPage("/FinanceDashboard");
                return RedirectToPage("/StudentDashboard");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid login credentials.");
                return Page();
            }
        }

        public async System.Threading.Tasks.Task<IActionResult> OnPostLogout()
        {
            await HttpContext.SignOutAsync("MyCookieAuth");
            return RedirectToPage("/Index");
        }
    }
}