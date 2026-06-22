using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace HitecUniPortal.Pages
{
    public class FacultyDashboardModel : PageModel
    {
        private readonly IConfiguration _config;
        public FacultyDashboardModel(IConfiguration config) { _config = config; }

        public dynamic? FacultyProfile { get; set; }
        public List<dynamic> Workload { get; set; } = new List<dynamic>();
        public List<dynamic> WorkloadReport { get; set; } = new List<dynamic>();
        public List<dynamic> EnrolledStudents { get; set; } = new List<dynamic>();

        [BindProperty]
        public int SelectedSectionID { get; set; }

        [BindProperty]
        public List<int> PresentStudentIDs { get; set; } = new List<int>();

        public async Task<IActionResult> OnGetAsync(int? sectionId)
        {
            if (!User.IsInRole("Faculty")) return RedirectToPage("/Index");
            
            string email = User.Identity?.Name ?? "";
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                
                // Get Faculty Profile
                string profileQuery = "SELECT TOP 1 * FROM Faculty WHERE Email = @Email";
                using (var cmd = new SqlCommand(profileQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            FacultyProfile = new {
                                FacultyID = reader["FacultyID"],
                                Name = reader["Name"],
                                Email = reader["Email"]
                            };
                        }
                    }
                }



                if (FacultyProfile != null)
                {
                    // Get Individual Workload
                    string loadQuery = @"SELECT s.SectionID, c.Name AS CourseName, c.Credits, sem.Name AS SemesterName, s.SeatCount, s.MaxSeats
                                         FROM Sections s
                                         JOIN Courses c ON s.CourseID = c.CourseID
                                         JOIN Semesters sem ON s.SemesterID = sem.SemesterID
                                         WHERE s.FacultyID = @FacultyID";
                    using (var cmd = new SqlCommand(loadQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@FacultyID", FacultyProfile.FacultyID);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                Workload.Add(new {
                                    SectionID = reader["SectionID"],
                                    CourseName = reader["CourseName"].ToString(),
                                    Credits = reader["Credits"],
                                    Semester = reader["SemesterName"].ToString(),
                                    SeatCount = reader["SeatCount"],
                                    MaxSeats = reader["MaxSeats"]
                                });
                            }
                        }
                    }

                    // Get Global Workload Report with RANK()
                    using (var cmd = new SqlCommand("GetFacultyWorkload", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@SemesterID", 1); // Default to Semester 1
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            var rawList = new List<dynamic>();
                            while (await reader.ReadAsync())
                            {
                                rawList.Add(new {
                                    Name = reader["Name"].ToString(),
                                    TotalSections = Convert.ToInt32(reader["TotalSections"]),
                                    TotalCreditsTaught = Convert.ToInt32(reader["TotalCreditsTaught"])
                                });
                            }

                            // Sort by total credits descending
                            rawList.Sort((a, b) => b.TotalCreditsTaught.CompareTo(a.TotalCreditsTaught));
                            int rank = 1;
                            for (int i = 0; i < rawList.Count; i++)
                            {
                                if (i > 0 && rawList[i].TotalCreditsTaught < rawList[i - 1].TotalCreditsTaught)
                                {
                                    rank = i + 1;
                                }
                                WorkloadReport.Add(new {
                                    Name = rawList[i].Name,
                                    TotalSections = rawList[i].TotalSections,
                                    TotalCreditsTaught = rawList[i].TotalCreditsTaught,
                                    WorkloadRank = rank
                                });
                            }
                        }
                    }
                }

                // If a section is selected, fetch enrolled students for Attendance/Grades
                if (sectionId.HasValue)
                {
                    SelectedSectionID = sectionId.Value;
                    string stuQuery = @"SELECT st.StudentID, st.Name 
                                        FROM Enrollments e
                                        JOIN Students st ON e.StudentID = st.StudentID
                                        WHERE e.SectionID = @SectionID";
                    using (var cmd = new SqlCommand(stuQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@SectionID", SelectedSectionID);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                EnrolledStudents.Add(new {
                                    StudentID = reader["StudentID"],
                                    Name = reader["Name"]
                                });
                            }
                        }
                    }
                }
            }
            return Page();
        }

        public async Task<IActionResult> OnPostMarkAttendanceAsync()
        {
            if (SelectedSectionID <= 0) return RedirectToPage();
            
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();

                // Fetch EnrollmentID and StudentID for all students in this section
                string query = "SELECT EnrollmentID, StudentID FROM Enrollments WHERE SectionID = @SectionID";
                var students = new List<(int EnrollmentID, int StudentID)>();
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SectionID", SelectedSectionID);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            students.Add((Convert.ToInt32(reader["EnrollmentID"]), Convert.ToInt32(reader["StudentID"])));
                        }
                    }
                }

                // Call MarkAttendance for each student
                using (var transaction = conn.BeginTransaction())
                {
                    try {
                        foreach (var student in students)
                        {
                            bool isPresent = PresentStudentIDs != null && PresentStudentIDs.Contains(student.StudentID);
                            using (var cmd = new SqlCommand("MarkAttendance", conn, transaction))
                            {
                                cmd.CommandType = System.Data.CommandType.StoredProcedure;
                                cmd.Parameters.AddWithValue("@EnrollmentID", student.EnrollmentID);
                                cmd.Parameters.AddWithValue("@ClassDate", DateTime.Today);
                                cmd.Parameters.AddWithValue("@IsPresent", isPresent);
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }
                        transaction.Commit();
                        TempData["SuccessMessage"] = "Attendance marked successfully!";
                    } catch (Exception ex) {
                        transaction.Rollback();
                        TempData["ErrorMessage"] = "Failed to mark attendance: " + ex.Message;
                    }
                }
            }
            return RedirectToPage(new { sectionId = SelectedSectionID });
        }

        public async Task<IActionResult> OnPostUploadGradesAsync(Microsoft.AspNetCore.Http.IFormFile GradeCSV)
        {
            if (SelectedSectionID <= 0 || GradeCSV == null || GradeCSV.Length == 0) return RedirectToPage(new { sectionId = SelectedSectionID });

            var table = new System.Data.DataTable();
            table.Columns.Add("EnrollmentID", typeof(int));
            table.Columns.Add("StudentID", typeof(int));
            table.Columns.Add("Marks", typeof(decimal));

            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                
                // Read CSV
                using (var reader = new System.IO.StreamReader(GradeCSV.OpenReadStream()))
                {
                    bool isHeader = true;
                    string? line;
                    while ((line = await reader.ReadLineAsync()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        if (isHeader) { isHeader = false; continue; } // skip header row

                        var values = line.Split(',');
                        if (values.Length >= 2)
                        {
                            if (int.TryParse(values[0], out int stuId) && decimal.TryParse(values[1], out decimal marks))
                            {
                                // We need EnrollmentID for this StudentID and SelectedSectionID
                                int? enrollmentId = null;
                                using(var cmd = new SqlCommand("SELECT EnrollmentID FROM Enrollments WHERE StudentID=@S AND SectionID=@Sec", conn))
                                {
                                    cmd.Parameters.AddWithValue("@S", stuId);
                                    cmd.Parameters.AddWithValue("@Sec", SelectedSectionID);
                                    var res = await cmd.ExecuteScalarAsync();
                                    if(res != null && res != DBNull.Value) enrollmentId = Convert.ToInt32(res);
                                }

                                if(enrollmentId.HasValue)
                                    table.Rows.Add(enrollmentId.Value, stuId, marks);
                            }
                        }
                    }
                }

                if (table.Rows.Count > 0)
                {
                    using (var cmd = new SqlCommand("ImportBulkGrades", conn))
                    {
                        cmd.CommandType = System.Data.CommandType.StoredProcedure;
                        var tvpParam = cmd.Parameters.AddWithValue("@GradesTable", table);
                        tvpParam.SqlDbType = System.Data.SqlDbType.Structured;
                        tvpParam.TypeName = "dbo.GradesTableType";

                        await cmd.ExecuteNonQueryAsync();
                    }
                }
            }
            return RedirectToPage(new { sectionId = SelectedSectionID });
        }
    }
}
