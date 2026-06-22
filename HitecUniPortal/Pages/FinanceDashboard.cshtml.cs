using HitecUniPortal.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HitecUniPortal.Pages
{
    public class FinanceDashboardModel : PageModel
    {
        private readonly DatabaseService _db;

        public FinanceDashboardModel(DatabaseService db)
        {
            _db = db;
        }

        public IEnumerable<dynamic>? FeeDefaulters { get; set; }
        public List<dynamic> Analytics { get; set; } = new List<dynamic>();

        public async Task<IActionResult> OnGetAsync()
        {
            if (!User.IsInRole("Finance")) return RedirectToPage("/Index");

            FeeDefaulters = await _db.GetFeeDefaultersAsync();

            string connString = _db.GetType().GetField("_connectionString", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(_db)?.ToString() ?? "";
            using (var conn = new Microsoft.Data.SqlClient.SqlConnection(connString))
            {
                await conn.OpenAsync();
                
                string query = @"
                    SELECT 
                        SemesterName AS Semester,
                        ISNULL([Paid], 0) AS PaidTotal,
                        ISNULL([Pending], 0) AS PendingTotal,
                        SUM(ISNULL([Paid], 0)) OVER (ORDER BY StartDate ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) AS RunningTotalPaid
                    FROM (
                        SELECT sem.Name AS SemesterName, sem.StartDate, 
                               CASE WHEN f.IsPaid = 1 THEN 'Paid' ELSE 'Pending' END AS Status, 
                               f.Amount 
                        FROM Fees f
                        JOIN Semesters sem ON f.SemesterID = sem.SemesterID
                    ) AS SourceTable
                    PIVOT (
                        SUM(Amount) FOR Status IN ([Paid], [Pending])
                    ) AS PivotTable
                ";
                using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(query, conn))
                {
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            Analytics.Add(new { 
                                Semester = reader["Semester"].ToString(), 
                                PaidTotal = reader["PaidTotal"],
                                PendingTotal = reader["PendingTotal"],
                                RunningTotalPaid = reader["RunningTotalPaid"]
                            });
                        }
                    }
                }
            }
            return Page();
        }

        public async Task<IActionResult> OnPostPayFeeAsync(int feeId, decimal amount)
        {
            if (feeId > 0 && amount > 0)
            {
                await _db.ProcessFeePaymentAsync(feeId, amount);
            }
            return RedirectToPage();
        }
    }
}
