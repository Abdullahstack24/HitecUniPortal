using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HitecUniPortal.Pages
{
    public class LibraryDashboardModel : PageModel
    {
        private readonly IConfiguration _config;
        public LibraryDashboardModel(IConfiguration config) { _config = config; }

        public List<dynamic> SearchResults { get; set; } = new List<dynamic>();
        public List<dynamic> ActiveBorrowings { get; set; } = new List<dynamic>();

        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty]
        public int StudentIDForIssue { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!User.IsInRole("Library")) return RedirectToPage("/Index");
            
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();

                // Fetch Search Results if search term is provided
                if (!string.IsNullOrEmpty(SearchTerm))
                {
                    string searchQuery = @"
                        SELECT ItemID, Title, ItemType, TotalCopies, AvailableCopies 
                        FROM LibraryItems 
                        WHERE Title LIKE @Term OR ItemType LIKE @Term";
                    
                    using (var cmd = new SqlCommand(searchQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Term", "%" + SearchTerm + "%");
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                SearchResults.Add(new {
                                    ItemID = reader["ItemID"],
                                    Title = reader["Title"].ToString(),
                                    ItemType = reader["ItemType"].ToString(),
                                    TotalCopies = reader["TotalCopies"],
                                    AvailableCopies = reader["AvailableCopies"]
                                });
                            }
                        }
                    }
                }

                // Fetch Active Borrowings for Return Management
                string borrowingsQuery = @"
                    SELECT b.BorrowID, s.Name AS StudentName, s.Email AS StudentEmail, li.Title AS BookTitle, b.BorrowDate, b.DueDate
                    FROM Borrowings b
                    JOIN LibraryItems li ON b.ItemID = li.ItemID
                    JOIN Students s ON b.StudentID = s.StudentID
                    WHERE b.IsReturned = 0
                    ORDER BY b.DueDate ASC";
                
                using (var cmd = new SqlCommand(borrowingsQuery, conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            ActiveBorrowings.Add(new {
                                BorrowID = reader["BorrowID"],
                                StudentName = reader["StudentName"].ToString(),
                                StudentEmail = reader["StudentEmail"].ToString(),
                                BookTitle = reader["BookTitle"].ToString(),
                                BorrowDate = Convert.ToDateTime(reader["BorrowDate"]),
                                DueDate = Convert.ToDateTime(reader["DueDate"])
                            });
                        }
                    }
                }
            }
            return Page();
        }

        public async Task<IActionResult> OnPostIssueBookAsync(int itemId)
        {
            if (StudentIDForIssue <= 0 || itemId <= 0) return RedirectToPage(new { SearchTerm = SearchTerm });
            
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                using (var cmd = new SqlCommand("IssueLibraryBook", conn))
                {
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@StudentID", StudentIDForIssue);
                    cmd.Parameters.AddWithValue("@ItemID", itemId);
                    cmd.Parameters.AddWithValue("@DueDate", System.DateTime.Today.AddDays(14));
                    try {
                        await cmd.ExecuteNonQueryAsync();
                        TempData["SuccessMessage"] = "Book issued successfully!";
                    } catch (SqlException ex) {
                        TempData["ErrorMessage"] = "Failed to issue book: " + ex.Message;
                    }
                }
            }
            return RedirectToPage(new { SearchTerm = SearchTerm });
        }

        public async Task<IActionResult> OnPostReturnBookAsync(int borrowId)
        {
            if (borrowId <= 0) return RedirectToPage(new { SearchTerm = SearchTerm });
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                using (var cmd = new SqlCommand("ReturnLibraryBook", conn))
                {
                    cmd.CommandType = System.Data.CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@BorrowID", borrowId);
                    try {
                        await cmd.ExecuteNonQueryAsync();
                        TempData["SuccessMessage"] = "Book returned successfully!";
                    } catch (SqlException ex) {
                        TempData["ErrorMessage"] = "Failed to return book: " + ex.Message;
                    }
                }
            }
            return RedirectToPage(new { SearchTerm = SearchTerm });
        }
    }
}
