using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HitecUniPortal.Pages
{
    public class AdminDashboardModel : PageModel
    {
        private readonly IConfiguration _config;
        public AdminDashboardModel(IConfiguration config) { _config = config; }

        public List<dynamic> StudentsList { get; set; } = new List<dynamic>();
        public List<dynamic> AuditLogs { get; set; } = new List<dynamic>();

        [BindProperty(SupportsGet = true)]
        public string? TableNameFilter { get; set; }
        
        [BindProperty(SupportsGet = true)]
        public string? ActionFilter { get; set; }

        public List<dynamic> DeptEnrollment { get; set; } = new List<dynamic>();

        public async Task<IActionResult> OnGetAsync()
        {
            if (!User.IsInRole("Admin")) return RedirectToPage("/Index");
            
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                
                // Get Dept Enrollment
                using (var cmd = new SqlCommand("GetDepartmentEnrollment", conn))
                {
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            DeptEnrollment.Add(new {
                                DepartmentName = reader["Department"],
                                TotalEnrollments = reader["TotalEnrollments"],
                                DeptRank = reader["DeptRank"]
                            });
                        }
                    }
                }

                // Get All Students
                string stuQuery = "SELECT StudentID, Name, Email, DepartmentID, Balance FROM Students";
                using (var cmd = new SqlCommand(stuQuery, conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            StudentsList.Add(new {
                                StudentID = reader["StudentID"],
                                Name = reader["Name"],
                                Email = reader["Email"],
                                DepartmentID = reader["DepartmentID"],
                                Balance = reader["Balance"]
                            });
                        }
                    }
                }

                // Get Audit Logs
                string auditQuery = "SELECT LogID, TableName, RecordID, OldValue, NewValue, ChangedAt FROM AuditLog WHERE 1=1";
                if (!string.IsNullOrEmpty(TableNameFilter)) auditQuery += " AND TableName = @T";
                auditQuery += " ORDER BY ChangedAt DESC";

                using (var cmd = new SqlCommand(auditQuery, conn))
                {
                    if (!string.IsNullOrEmpty(TableNameFilter)) cmd.Parameters.AddWithValue("@T", TableNameFilter);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            string oldValue = reader["OldValue"]?.ToString() ?? "";
                            string newValue = reader["NewValue"]?.ToString() ?? "";
                            string actionType = string.IsNullOrEmpty(oldValue) ? "INSERT" : "UPDATE";

                            // If filtering by ActionType, skip if it doesn't match
                            if (!string.IsNullOrEmpty(ActionFilter) && actionType != ActionFilter) continue;

                            AuditLogs.Add(new {
                                LogID = reader["LogID"],
                                TableName = reader["TableName"],
                                RecordID = reader["RecordID"],
                                ActionType = actionType,
                                OldValue = oldValue,
                                NewValue = newValue,
                                ActionDate = Convert.ToDateTime(reader["ChangedAt"]),
                                ChangedBy = "System (RLS/Triggers)"
                            });
                        }
                    }
                }
            }
            return Page();
        }

        public async Task<IActionResult> OnPostUploadStudentsCSVAsync(Microsoft.AspNetCore.Http.IFormFile StudentCSV)
        {
            if (StudentCSV == null || StudentCSV.Length == 0) return RedirectToPage();

            var students = new List<(int DepartmentID, string Name, string Email, decimal Balance)>();

            using (var reader = new System.IO.StreamReader(StudentCSV.OpenReadStream()))
            {
                bool isHeader = true;
                string? line;
                while ((line = await reader.ReadLineAsync()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    if (isHeader) { isHeader = false; continue; } // skip header row

                    var values = line.Split(',');
                    if (values.Length >= 4)
                    {
                        if (int.TryParse(values[0], out int deptId) && decimal.TryParse(values[3], out decimal balance))
                        {
                            students.Add((deptId, values[1].Trim(), values[2].Trim(), balance));
                        }
                    }
                }
            }

            if (students.Count > 0)
            {
                string connString = _config.GetConnectionString("DefaultConnection") ?? "";
                using (var conn = new SqlConnection(connString))
                {
                    await conn.OpenAsync();
                    using (var transaction = conn.BeginTransaction())
                    {
                        try {
                            foreach (var student in students)
                            {
                                // 1. Insert Student
                                string insertStudentQuery = @"
                                    INSERT INTO Students (DepartmentID, Name, Email, Balance)
                                    VALUES (@DeptID, @Name, @Email, @Balance);";
                                using (var cmd = new SqlCommand(insertStudentQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@DeptID", student.DepartmentID);
                                    cmd.Parameters.AddWithValue("@Name", student.Name);
                                    cmd.Parameters.AddWithValue("@Email", student.Email);
                                    cmd.Parameters.AddWithValue("@Balance", student.Balance);
                                    await cmd.ExecuteNonQueryAsync();
                                }

                                // 2. Insert User (so they can log in as Student)
                                string checkUserQuery = "SELECT COUNT(1) FROM Users WHERE Username = @Username";
                                int userCount = 0;
                                using (var cmd = new SqlCommand(checkUserQuery, conn, transaction))
                                {
                                    cmd.Parameters.AddWithValue("@Username", student.Email);
                                    userCount = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                                }

                                if (userCount == 0)
                                {
                                    string insertUserQuery = @"
                                        INSERT INTO Users (Username, PasswordHash, Role)
                                        VALUES (@Username, 'hashedpwd', 'Student');";
                                    using (var cmd = new SqlCommand(insertUserQuery, conn, transaction))
                                    {
                                        cmd.Parameters.AddWithValue("@Username", student.Email);
                                        await cmd.ExecuteNonQueryAsync();
                                    }
                                }
                            }
                            transaction.Commit();
                            TempData["SuccessMessage"] = $"Successfully imported {students.Count} students and created their login credentials!";
                        } catch (System.Exception ex) {
                            transaction.Rollback();
                            TempData["ErrorMessage"] = "Failed to import: " + ex.Message;
                        }
                    }
                }
            }
            return RedirectToPage();
        }
    }
}
