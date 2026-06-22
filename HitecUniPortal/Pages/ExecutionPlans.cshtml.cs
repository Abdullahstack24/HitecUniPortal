using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HitecUniPortal.Pages
{
    public class ExecutionPlansModel : PageModel
    {
        private readonly IConfiguration _config;
        public ExecutionPlansModel(IConfiguration config) { _config = config; }

        public List<dynamic> Plans { get; set; } = new List<dynamic>();

        public async Task<IActionResult> OnGetAsync()
        {
            if (!User.IsInRole("Admin")) return RedirectToPage("/Index");
            
            string connString = _config.GetConnectionString("DefaultConnection") ?? "";
            
            using (var conn = new SqlConnection(connString))
            {
                await conn.OpenAsync();
                
                string query = @"
                    SELECT TOP 10
                        qs.total_worker_time AS TotalWorkerTime,
                        qs.execution_count AS ExecutionCount,
                        SUBSTRING(st.text, (qs.statement_start_offset/2) + 1,
                            ((CASE statement_end_offset 
                                WHEN -1 THEN DATALENGTH(st.text) 
                                ELSE qs.statement_end_offset END 
                                - qs.statement_start_offset)/2) + 1) AS QueryText,
                        qp.query_plan AS QueryPlan
                    FROM sys.dm_exec_query_stats AS qs
                    CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) AS st
                    CROSS APPLY sys.dm_exec_query_plan(qs.plan_handle) AS qp
                    WHERE st.text NOT LIKE '%sys.dm_exec_query_stats%'
                    ORDER BY qs.total_worker_time DESC;";
                    
                try {
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            int id = 0;
                            while (await reader.ReadAsync())
                            {
                                id++;
                                Plans.Add(new {
                                    Id = id,
                                    TotalWorkerTime = reader["TotalWorkerTime"],
                                    ExecutionCount = reader["ExecutionCount"],
                                    QueryText = reader["QueryText"]?.ToString() ?? "",
                                    QueryPlan = reader["QueryPlan"]?.ToString() ?? ""
                                });
                            }
                        }
                    }
                } catch {
                    // Ignore permissions issues if VIEW SERVER STATE is missing
                }
            }
            return Page();
        }
    }
}
