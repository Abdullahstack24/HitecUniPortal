using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace HitecUniPortal.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection") ?? "";
        }

        public IDbConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }

        public async Task<IEnumerable<dynamic>> GetStudentDashboardAsync()
        {
            using var connection = CreateConnection();
            return await connection.QueryAsync("SELECT * FROM vw_StudentDashboard");
        }

        public async Task<IEnumerable<dynamic>> GetFeeDefaultersAsync()
        {
            using var connection = CreateConnection();
            return await connection.QueryAsync("SELECT * FROM vw_FeeDefaulters");
        }

        public async Task<IEnumerable<dynamic>> SearchCoursesAsync(string courseName, int? departmentId, int? minCredits)
        {
            using var connection = CreateConnection();
            var parameters = new { CourseName = courseName, DepartmentID = departmentId, MinCredits = minCredits };
            return await connection.QueryAsync("SearchCourses", parameters, commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetFacultyWorkloadAsync(int semesterId)
        {
            using var connection = CreateConnection();
            var parameters = new { SemesterID = semesterId };
            return await connection.QueryAsync("GetFacultyWorkload", parameters, commandType: CommandType.StoredProcedure);
        }
        
        public async Task ProcessFeePaymentAsync(int feeId, decimal amount)
        {
            using var connection = CreateConnection();
            var parameters = new { FeeID = feeId, Amount = amount };
            await connection.ExecuteAsync("ProcessFeePayment", parameters, commandType: CommandType.StoredProcedure);
        }
        
        public async Task<IEnumerable<dynamic>> GetCourseCatalogAsync()
        {
            using var connection = CreateConnection();
            return await connection.QueryAsync("SELECT * FROM vw_CourseCatalog");
        }
        
        public async Task<IEnumerable<dynamic>> GetActiveSectionsAsync()
        {
            using var connection = CreateConnection();
            return await connection.QueryAsync("SELECT * FROM vw_ActiveSections");
        }
    }
}
