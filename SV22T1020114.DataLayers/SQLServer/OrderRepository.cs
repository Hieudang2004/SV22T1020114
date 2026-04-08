using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020114.DataLayers.Interfaces;
using SV22T1020114.Models.Common;
using SV22T1020114.Models.Sales;

namespace SV22T1020114.DataLayers.SQLServer
{
    /// <summary>
    /// Thao tác dữ liệu với đơn hàng
    /// </summary>
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        /// <summary>
        /// Constructor
        /// </summary>
        /// <param name="connectionString"></param>
        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Tìm kiếm đơn hàng có phân trang
        /// </summary>
        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            string countSql = @"SELECT COUNT(DISTINCT o.OrderID)
                            FROM Orders o
                            LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                            WHERE ISNULL(c.CustomerName, '') LIKE @SearchValue
                            AND (@Status IS NULL OR @Status = 0 OR o.Status = @Status)
                            AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                            AND (@DateTo IS NULL OR o.OrderTime <= @DateTo)";

            result.RowCount = await connection.ExecuteScalarAsync<int>(
                countSql,
                new
                {
                    SearchValue = $"%{input.SearchValue}%",
                    Status = (int)input.Status,
                    DateFrom = input.DateFrom,
                    DateTo = input.DateTo
                });

            string dataSql = @"SELECT 
                    o.OrderID,
                    o.OrderTime,
                    o.AcceptTime,
                    o.FinishedTime,
                    o.Status,

                    c.CustomerName,
                    c.ContactName AS CustomerContactName,
                    c.Email AS CustomerEmail,
                    c.Phone AS CustomerPhone,
                    c.Address AS CustomerAddress,

                    e.FullName AS EmployeeName,

                    ISNULL(SUM(d.Quantity * d.SalePrice), 0) AS TotalAmount

                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN OrderDetails d ON o.OrderID = d.OrderID

                WHERE ISNULL(c.CustomerName, '') LIKE @SearchValue
                AND (@Status IS NULL OR @Status = 0 OR o.Status = @Status)
                AND (@DateFrom IS NULL OR o.OrderTime >= @DateFrom)
                AND (@DateTo IS NULL OR o.OrderTime <= @DateTo)

                GROUP BY 
                    o.OrderID, o.OrderTime, o.AcceptTime, o.FinishedTime, o.Status,
                    c.CustomerName, c.ContactName, c.Email, c.Phone, c.Address,
                    e.FullName

                ORDER BY o.OrderTime DESC
                OFFSET @Offset ROWS
                FETCH NEXT @PageSize ROWS ONLY";

            var data = await connection.QueryAsync<OrderViewInfo>(
                dataSql,
                new
                {
                    SearchValue = $"%{input.SearchValue}%",
                    Status = (int?)input.Status,
                    DateFrom = input.DateFrom,
                    DateTo = input.DateTo,
                    Offset = input.Offset,
                    PageSize = input.PageSize
                });

            result.DataItems = data.ToList();
            return result;
        }

        /// <summary>
        /// Lấy thông tin chi tiết một đơn hàng
        /// </summary>
        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            // Select order with customer and employee info and total amount
            string sql = @"SELECT 
                    o.OrderID,
                    o.OrderTime,
                    o.AcceptTime,
                    o.FinishedTime,
                    o.Status,
                    o.DeliveryProvince,
                    o.DeliveryAddress,
                    o.CustomerID,
                    o.EmployeeID,

                    c.CustomerName,
                    c.ContactName AS CustomerContactName,
                    c.Email AS CustomerEmail,
                    c.Phone AS CustomerPhone,
                    c.Address AS CustomerAddress,

                    e.FullName AS EmployeeName,

                    ISNULL(SUM(d.Quantity * d.SalePrice), 0) AS TotalAmount

                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                LEFT JOIN OrderDetails d ON o.OrderID = d.OrderID

                WHERE o.OrderID = @orderID

                GROUP BY 
                    o.OrderID, o.OrderTime, o.AcceptTime, o.FinishedTime, o.Status,
                    o.DeliveryProvince, o.DeliveryAddress, o.CustomerID, o.EmployeeID,
                    c.CustomerName, c.ContactName, c.Email, c.Phone, c.Address,
                    e.FullName";

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(
                sql,
                new { orderID });
        }

        /// <summary>
        /// Bổ sung đơn hàng
        /// </summary>
        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Orders
                          (CustomerID, EmployeeID, OrderTime, Status, DeliveryProvince, DeliveryAddress)
                           VALUES
                          (@CustomerID, @EmployeeID, @OrderTime, @Status, @DeliveryProvince, @DeliveryAddress);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        /// <summary>
        /// Cập nhật đơn hàng
        /// </summary>
        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE Orders
                           SET Status = @Status
                           WHERE OrderID = @OrderID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa đơn hàng
        /// </summary>
        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM Orders
                           WHERE OrderID = @orderID";

            int rows = await connection.ExecuteAsync(sql, new { orderID });
            return rows > 0;
        }

        /// <summary>
        /// Lấy danh sách mặt hàng trong đơn
        /// </summary>
        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT
                                d.OrderID,
                                d.ProductID,
                                p.ProductName,
                                d.Quantity,
                                d.SalePrice
                           FROM OrderDetails d
                                JOIN Products p ON d.ProductID = p.ProductID
                           WHERE d.OrderID = @orderID";

            var data = await connection.QueryAsync<OrderDetailViewInfo>(
                sql,
                new { orderID });

            return data.ToList();
        }

        /// <summary>
        /// Lấy thông tin một mặt hàng trong đơn
        /// </summary>
        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"SELECT
                                d.OrderID,
                                d.ProductID,
                                p.ProductName,
                                d.Quantity,
                                d.SalePrice
                           FROM OrderDetails d
                                JOIN Products p ON d.ProductID = p.ProductID
                           WHERE d.OrderID = @orderID
                             AND d.ProductID = @productID";

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                sql,
                new { orderID, productID });
        }

        /// <summary>
        /// Thêm mặt hàng vào đơn
        /// </summary>
        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO OrderDetails
                          (OrderID, ProductID, Quantity, SalePrice)
                           VALUES
                          (@OrderID, @ProductID, @Quantity, @SalePrice)";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Cập nhật mặt hàng trong đơn
        /// </summary>
        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"UPDATE OrderDetails
                           SET Quantity = @Quantity,
                               SalePrice = @SalePrice
                           WHERE OrderID = @OrderID
                             AND ProductID = @ProductID";

            int rows = await connection.ExecuteAsync(sql, data);
            return rows > 0;
        }

        /// <summary>
        /// Xóa mặt hàng khỏi đơn
        /// </summary>
        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"DELETE FROM OrderDetails
                           WHERE OrderID = @orderID
                             AND ProductID = @productID";

            int rows = await connection.ExecuteAsync(
                sql,
                new { orderID, productID });

            return rows > 0;
        }
    }
}

