using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;
using System.Data;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HitecUniPortal.Pages
{
    public class StudentDashboardModel : PageModel
    {
        private readonly IConfiguration _config;
        public StudentDashboardModel(IConfiguration config) { _config = config; }

        public dynamic? StudentProfile { get; set; }
        public List<dynamic> AvailableSections { get; set; } = new List<dynamic>();
        public List<dynamic> EnrolledCourses { get; set; } = new List<dynamic>();
        public List<dynamic> PaymentHistory { get; set; } = new List<dynamic>();
        public List<dynamic> StudentFees { get; set; } = new List<dynamic>();
        public List<dynamic> LibraryBorrowings { get; set; } = new List<dynamic>();
        public dynamic? HostelAllocation { get; set; }

        [BindProperty]
        public int SectionIDToRegister { get; set; }

        [BindProperty]
        public int FeeIDToPay { get; set; }

        [BindProperty]
        public decimal PaymentAmount { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!User.IsInRole("Student")) return RedirectToPage("/Index");
            
            string email = User.Identity?.Name ?? "";
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                
                // Get Student Profile from vw_StudentDashboard
                string profileQuery = "SELECT TOP 1 * FROM vw_StudentDashboard WHERE Email = @Email";
                using (var cmd = new SqlCommand(profileQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            StudentProfile = new {
                                StudentID = reader["StudentID"],
                                Name = reader["Name"],
                                Email = reader["Email"],
                                Balance = reader["Balance"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["Balance"]),
                                CGPA = reader["CGPA"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["CGPA"])
                            };
                        }
                    }
                }

                if (StudentProfile != null)
                {
                    int studentId = Convert.ToInt32(StudentProfile.StudentID);

                    // Set SESSION_CONTEXT for Row-Level Security
                    using (var ctxCmd = new SqlCommand("EXEC sp_set_session_context @key=N'StudentID', @value=@sid", conn))
                    {
                        ctxCmd.Parameters.AddWithValue("@sid", studentId);
                        await ctxCmd.ExecuteNonQueryAsync();
                    }

                    // Get Available Sections (Active sections student is not already enrolled in)
                    string sectionsQuery = @"
                        SELECT s.SectionID, c.Name AS CourseName, c.Credits, sem.Name AS SemesterName, f.Name AS FacultyName, s.SeatCount, s.MaxSeats
                        FROM Sections s
                        JOIN Courses c ON s.CourseID = c.CourseID
                        JOIN Semesters sem ON s.SemesterID = sem.SemesterID
                        JOIN Faculty f ON s.FacultyID = f.FacultyID
                        WHERE s.SectionID NOT IN (
                            SELECT SectionID FROM Enrollments WHERE StudentID = @StudentID
                        )";
                    using (var cmd = new SqlCommand(sectionsQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentID", studentId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                AvailableSections.Add(new {
                                    SectionID = reader["SectionID"],
                                    CourseName = reader["CourseName"],
                                    Credits = reader["Credits"],
                                    SemesterName = reader["SemesterName"].ToString(),
                                    FacultyName = reader["FacultyName"].ToString(),
                                    SeatCount = reader["SeatCount"],
                                    MaxSeats = reader["MaxSeats"]
                                });
                            }
                        }
                    }

                    // Get Current Enrolled Courses (with attendance/grades/letter grade)
                    string enrolledQuery = @"
                        SELECT e.EnrollmentID, c.Name AS CourseName, c.Credits, sem.Name AS SemesterName, f.Name AS FacultyName,
                               g.Marks, g.LetterGrade,
                               dbo.fn_GetAttendancePercentage(e.EnrollmentID) AS AttendancePercentage
                        FROM Enrollments e
                        JOIN Sections s ON e.SectionID = s.SectionID
                        JOIN Courses c ON s.CourseID = c.CourseID
                        JOIN Semesters sem ON s.SemesterID = sem.SemesterID
                        JOIN Faculty f ON s.FacultyID = f.FacultyID
                        LEFT JOIN Grades g ON e.EnrollmentID = g.EnrollmentID
                        WHERE e.StudentID = @StudentID";
                    using (var cmd = new SqlCommand(enrolledQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentID", studentId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                EnrolledCourses.Add(new {
                                    EnrollmentID = reader["EnrollmentID"],
                                    CourseName = reader["CourseName"],
                                    Credits = reader["Credits"],
                                    SemesterName = reader["SemesterName"].ToString(),
                                    FacultyName = reader["FacultyName"].ToString(),
                                    Marks = reader["Marks"] == DBNull.Value ? null : (decimal?)Convert.ToDecimal(reader["Marks"]),
                                    LetterGrade = reader["LetterGrade"]?.ToString(),
                                    AttendancePercentage = reader["AttendancePercentage"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["AttendancePercentage"])
                                });
                            }
                        }
                    }

                    // Get Outstanding Fees
                    string feesQuery = @"
                        SELECT f.FeeID, sem.Name AS SemesterName, f.Amount, f.DueDate, f.IsPaid
                        FROM Fees f
                        JOIN Semesters sem ON f.SemesterID = sem.SemesterID
                        WHERE f.StudentID = @StudentID AND f.IsPaid = 0
                        ORDER BY f.DueDate DESC";
                    using (var cmd = new SqlCommand(feesQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentID", studentId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                StudentFees.Add(new {
                                    FeeID = reader["FeeID"],
                                    SemesterName = reader["SemesterName"].ToString(),
                                    Amount = Convert.ToDecimal(reader["Amount"]),
                                    DueDate = Convert.ToDateTime(reader["DueDate"]),
                                    IsPaid = Convert.ToBoolean(reader["IsPaid"])
                                });
                            }
                        }
                    }

                    // Get Payment History
                    string paymentQuery = @"
                        SELECT p.Amount, p.PaymentDate, sem.Name AS SemesterName
                        FROM Payments p
                        JOIN Fees f ON p.FeeID = f.FeeID
                        JOIN Semesters sem ON f.SemesterID = sem.SemesterID
                        WHERE f.StudentID = @StudentID
                        ORDER BY p.PaymentDate DESC";
                    using (var cmd = new SqlCommand(paymentQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentID", studentId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                PaymentHistory.Add(new {
                                    Amount = Convert.ToDecimal(reader["Amount"]),
                                    PaymentDate = Convert.ToDateTime(reader["PaymentDate"]),
                                    Semester = reader["SemesterName"].ToString()
                                });
                            }
                        }
                    }

                    // Get Library Borrowings
                    string libraryQuery = @"
                        SELECT b.BorrowID, li.Title, li.ItemType, b.BorrowDate, b.DueDate, b.ReturnDate, b.IsReturned
                        FROM Borrowings b
                        JOIN LibraryItems li ON b.ItemID = li.ItemID
                        WHERE b.StudentID = @StudentID
                        ORDER BY b.BorrowDate DESC";
                    using (var cmd = new SqlCommand(libraryQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentID", studentId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                LibraryBorrowings.Add(new {
                                    BorrowID = reader["BorrowID"],
                                    Title = reader["Title"].ToString(),
                                    ItemType = reader["ItemType"].ToString(),
                                    BorrowDate = Convert.ToDateTime(reader["BorrowDate"]),
                                    DueDate = Convert.ToDateTime(reader["DueDate"]),
                                    ReturnDate = reader["ReturnDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["ReturnDate"]),
                                    IsReturned = Convert.ToBoolean(reader["IsReturned"])
                                });
                            }
                        }
                    }

                    // Get Hostel Room Allocation
                    string hostelQuery = @"
                        SELECT TOP 1 h.Name AS HostelName, hr.RoomNumber, ra.AllocationDate
                        FROM RoomAllocations ra
                        JOIN HostelRooms hr ON ra.RoomID = hr.RoomID
                        JOIN Hostels h ON hr.HostelID = h.HostelID
                        WHERE ra.StudentID = @StudentID";
                    using (var cmd = new SqlCommand(hostelQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentID", studentId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                HostelAllocation = new {
                                    HostelName = reader["HostelName"].ToString(),
                                    RoomNumber = reader["RoomNumber"].ToString(),
                                    AllocationDate = Convert.ToDateTime(reader["AllocationDate"])
                                };
                            }
                        }
                    }
                }
            }
            return Page();
        }

        public async Task<IActionResult> OnPostRegisterCourseAsync(int studentId)
        {
            if (SectionIDToRegister <= 0) return RedirectToPage();
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                string query = "INSERT INTO Enrollments (StudentID, SectionID) VALUES (@StudentID, @SectionID)";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@StudentID", studentId);
                    cmd.Parameters.AddWithValue("@SectionID", SectionIDToRegister);
                    try {
                        await cmd.ExecuteNonQueryAsync();
                        TempData["SuccessMessage"] = "Successfully registered for section!";
                    } catch (SqlException ex) {
                        TempData["ErrorMessage"] = "Error registering: " + ex.Message;
                    }
                }
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostPayFeeAsync(int studentId)
        {
            if (PaymentAmount <= 0 || FeeIDToPay <= 0) return RedirectToPage();
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                using (var cmd = new SqlCommand("ProcessFeePayment", conn))
                {
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@FeeID", FeeIDToPay);
                    cmd.Parameters.AddWithValue("@Amount", PaymentAmount);
                    try {
                        await cmd.ExecuteNonQueryAsync();
                        TempData["SuccessMessage"] = "Payment processed successfully!";
                    } catch (Exception ex) {
                        TempData["ErrorMessage"] = "Payment failed: " + ex.Message;
                    }
                }
            }
            return RedirectToPage();
        }
        public async Task<IActionResult> OnPostDownloadTranscriptAsync(int studentId)
        {
            if (studentId <= 0) return RedirectToPage();
            QuestPDF.Settings.License = LicenseType.Community;

            var items = new List<dynamic>();
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                using (var cmd = new SqlCommand("GenerateTranscript", conn))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@StudentID", studentId);
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            items.Add(new {
                                Semester = reader["Semester"].ToString(),
                                CourseName = reader["CourseName"].ToString(),
                                Marks = reader["Marks"],
                                LetterGrade = reader["LetterGrade"].ToString(),
                                RunningTotalCredits = reader["RunningTotalCredits"]
                            });
                        }
                    }
                }
            }

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Text("Student Transcript").SemiBold().FontSize(24).FontColor(Colors.Blue.Darken2);

                    page.Content().PaddingVertical(1, Unit.Centimetre).Column(x =>
                    {
                        x.Item().Table(t =>
                        {
                            t.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn();
                                columns.RelativeColumn(2);
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                                columns.RelativeColumn();
                            });
                            t.Header(h =>
                            {
                                h.Cell().Text("Semester").SemiBold();
                                h.Cell().Text("Course").SemiBold();
                                h.Cell().Text("Marks").SemiBold();
                                h.Cell().Text("Grade").SemiBold();
                                h.Cell().Text("Total Credits").SemiBold();
                            });
                            foreach (var item in items)
                            {
                                t.Cell().Text((string)item.Semester);
                                t.Cell().Text((string)item.CourseName);
                                t.Cell().Text(((object)item.Marks)?.ToString() ?? "");
                                t.Cell().Text((string)item.LetterGrade);
                                t.Cell().Text(((object)item.RunningTotalCredits)?.ToString() ?? "");
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                        x.Span(" of ");
                        x.TotalPages();
                    });
                });
            });

            byte[] pdfBytes = document.GeneratePdf();
            return File(pdfBytes, "application/pdf", $"Transcript_{studentId}.pdf");
        }
    }
}
