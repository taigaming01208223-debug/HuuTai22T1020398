using Dapper;
using SV22T1020398.DataLayers.Interfaces;
using SV22T1020398.Models.Common;
using SV22T1020398.Models.HR;

namespace SV22T1020398.DataLayers.SQLServer
{
    /// <summary>
    /// Triển khai các phép xử lý dữ liệu cho Entity Employee trên SQL Server sử dụng Dapper
    /// </summary>
    public class EmployeeRepository : BaseRepository, IEmployeeRepository
    {
        public EmployeeRepository(string connectionString) : base(connectionString)
        {
        }

        public async Task<int> AddAsync(Employee data)
        {
            using var connection = GetConnection();
            string sql = @"
                INSERT INTO Employees (FullName, BirthDate, Address, Phone, Email, Photo, IsWorking)
                VALUES (@FullName, @BirthDate, @Address, @Phone, @Email, @Photo, @IsWorking);
                
                -- Lấy mã (ID) vừa được tự sinh (IDENTITY)
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = GetConnection();
            string sql = "DELETE FROM Employees WHERE EmployeeID = @EmployeeID";

            int rowsAffected = await connection.ExecuteAsync(sql, new { EmployeeID = id });
            return rowsAffected > 0;
        }

        public async Task<Employee?> GetAsync(int id)
        {
            using var connection = GetConnection();
            string sql = "SELECT * FROM Employees WHERE EmployeeID = @EmployeeID";

            return await connection.QueryFirstOrDefaultAsync<Employee>(sql, new { EmployeeID = id });
        }

        public async Task<bool> IsUsedAsync(int id)
        {
            using var connection = GetConnection();

            // Giả định bảng Orders lưu thông tin đơn hàng do nhân viên phụ trách (EmployeeID)
            string sql = @"
                IF EXISTS(SELECT 1 FROM Orders WHERE EmployeeID = @EmployeeID)
                    SELECT 1;
                ELSE 
                    SELECT 0;";

            return await connection.ExecuteScalarAsync<bool>(sql, new { EmployeeID = id });
        }

        public async Task<PagedResult<Employee>> ListAsync(PaginationSearchInput input)
        {
            var result = new PagedResult<Employee>
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            // Từ khóa tìm kiếm (tìm tương đối)
            string searchValue = string.IsNullOrEmpty(input.SearchValue) ? "" : $"%{input.SearchValue}%";

            using var connection = GetConnection();

            // 1. Đếm tổng số dòng dữ liệu thỏa mãn điều kiện
            string countSql = @"
                SELECT COUNT(*)
                FROM Employees
                WHERE (@SearchValue = N'') 
                   OR (FullName LIKE @SearchValue) 
                   OR (Phone LIKE @SearchValue)
                   OR (Email LIKE @SearchValue)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, new { SearchValue = searchValue });

            // 2. Lấy danh sách phân trang (nếu có dữ liệu)
            if (result.RowCount > 0)
            {
                if (input.PageSize == 0)
                {
                    // Lấy tất cả (không phân trang)
                    string queryAllSql = @"
                        SELECT *
                        FROM Employees
                        WHERE (@SearchValue = N'') 
                           OR (FullName LIKE @SearchValue) 
                           OR (Phone LIKE @SearchValue)
                           OR (Email LIKE @SearchValue)
                        ORDER BY FullName";

                    var data = await connection.QueryAsync<Employee>(queryAllSql, new { SearchValue = searchValue });
                    result.DataItems = data.ToList();
                }
                else
                {
                    // Lấy phân trang
                    string queryPagedSql = @"
                        SELECT *
                        FROM Employees
                        WHERE (@SearchValue = N'') 
                           OR (FullName LIKE @SearchValue) 
                           OR (Phone LIKE @SearchValue)
                           OR (Email LIKE @SearchValue)
                        ORDER BY FullName
                        OFFSET @Offset ROWS
                        FETCH NEXT @PageSize ROWS ONLY";

                    var data = await connection.QueryAsync<Employee>(queryPagedSql, new
                    {
                        SearchValue = searchValue,
                        Offset = input.Offset,
                        PageSize = input.PageSize
                    });

                    result.DataItems = data.ToList();
                }
            }

            return result;
        }

        public async Task<bool> UpdateAsync(Employee data)
        {
            using var connection = GetConnection();
            string sql = @"
                UPDATE Employees
                SET FullName = @FullName,
                    BirthDate = @BirthDate,
                    Address = @Address,
                    Phone = @Phone,
                    Email = @Email,
                    Photo = @Photo,
                    IsWorking = @IsWorking
                WHERE EmployeeID = @EmployeeID";

            int rowsAffected = await connection.ExecuteAsync(sql, data);
            return rowsAffected > 0;
        }

        public async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            using var connection = GetConnection();

            // Nếu id = 0: Kiểm tra email nhân viên mới có bị trùng không.
            // Nếu id != 0: Kiểm tra email có bị trùng với nhân viên KHÁC không.
            string sql = @"
                IF EXISTS (
                    SELECT 1 
                    FROM Employees 
                    WHERE Email = @Email AND (@EmployeeID = 0 OR EmployeeID <> @EmployeeID)
                )
                    SELECT 1;
                ELSE
                    SELECT 0;";

            bool isExists = await connection.ExecuteScalarAsync<bool>(sql, new { Email = email, EmployeeID = id });

            // Trả về true nếu không tồn tại (hợp lệ)
            return !isExists;
        }

        public async Task<string?> GetRoleNamesAsync(int employeeId)
        {
            using var connection = GetConnection();
            string sql = "SELECT RoleNames FROM Employees WHERE EmployeeID = @EmployeeID";
            return await connection.QueryFirstOrDefaultAsync<string>(sql, new { EmployeeID = employeeId });
        }

        public async Task<bool> SaveRoleNamesAsync(int employeeId, string roleNames)
        {
            using var connection = GetConnection();
            string sql = "UPDATE Employees SET RoleNames = @RoleNames WHERE EmployeeID = @EmployeeID";
            int rows = await connection.ExecuteAsync(sql, new { RoleNames = roleNames, EmployeeID = employeeId });
            return rows > 0;
        }

    }
}