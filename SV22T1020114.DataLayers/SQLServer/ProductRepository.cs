using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020114.DataLayers.Interfaces;
using SV22T1020114.Models.Catalog;
using SV22T1020114.Models.Common;


namespace SV22T1020114.DataLayers.SQLServer
{
    /// <summary>
    /// Thực hiện các thao tác dữ liệu cho mặt hàng
    /// </summary>
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var result = new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            // xử lý search null
            var searchValue = string.IsNullOrWhiteSpace(input.SearchValue)
                ? ""
                : $"%{input.SearchValue}%";

            // ===== COUNT =====
            string countSql = @"
        SELECT COUNT(*)
        FROM Products
        WHERE (@SearchValue = '' OR ProductName LIKE @SearchValue)
          AND (@CategoryID = 0 OR CategoryID = @CategoryID)
          AND (@SupplierID = 0 OR SupplierID = @SupplierID)
          AND (@MinPrice = 0 OR Price >= @MinPrice)
          AND (@MaxPrice = 0 OR Price <= @MaxPrice)
    ";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, new
            {
                SearchValue = searchValue,
                input.CategoryID,
                input.SupplierID,
                input.MinPrice,
                input.MaxPrice
            });

            // ===== DATA =====
            string dataSql = @"
        SELECT *
        FROM Products
        WHERE (@SearchValue = '' OR ProductName LIKE @SearchValue)
          AND (@CategoryID = 0 OR CategoryID = @CategoryID)
          AND (@SupplierID = 0 OR SupplierID = @SupplierID)
          AND (@MinPrice = 0 OR Price >= @MinPrice)
          AND (@MaxPrice = 0 OR Price <= @MaxPrice)
        ORDER BY ProductName
        OFFSET @Offset ROWS
        FETCH NEXT @PageSize ROWS ONLY
    ";

            if (input.PageSize == 0)
            {
                dataSql = @"
            SELECT *
            FROM Products
            WHERE (@SearchValue = '' OR ProductName LIKE @SearchValue)
              AND (@CategoryID = 0 OR CategoryID = @CategoryID)
              AND (@SupplierID = 0 OR SupplierID = @SupplierID)
              AND (@MinPrice = 0 OR Price >= @MinPrice)
              AND (@MaxPrice = 0 OR Price <= @MaxPrice)
            ORDER BY ProductName
        ";
            }

            var data = await connection.QueryAsync<Product>(dataSql, new
            {
                SearchValue = searchValue,
                input.CategoryID,
                input.SupplierID,
                input.MinPrice,
                input.MaxPrice,
                Offset = input.Offset,
                PageSize = input.PageSize
            });

            result.DataItems = data.ToList();
            return result;
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            return await connection.QueryFirstOrDefaultAsync<Product>(
                @"SELECT p.*, 
                    c.CategoryName, 
                    s.SupplierName
                FROM Products p
                LEFT JOIN Categories c ON p.CategoryID = c.CategoryID
                LEFT JOIN Suppliers s ON p.SupplierID = s.SupplierID
                WHERE p.ProductID = @productID",
                new { productID });
        }

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Products
                          (ProductName,ProductDescription,SupplierID,CategoryID,Unit,Price,Photo,IsSelling)
                           VALUES
                          (@ProductName,@ProductDescription,@SupplierID,@CategoryID,@Unit,@Price,@Photo,@IsSelling);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"UPDATE Products
                  SET ProductName=@ProductName,
                      ProductDescription=@ProductDescription,
                      SupplierID=@SupplierID,
                      CategoryID=@CategoryID,
                      Unit=@Unit,
                      Price=@Price,
                      Photo=@Photo,
                      IsSelling=@IsSelling
                  WHERE ProductID=@ProductID",
                data);

            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                "DELETE FROM Products WHERE ProductID=@productID",
                new { productID });

            return rows > 0;
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            int count = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*)
                  FROM OrderDetails
                  WHERE ProductID=@productID",
                new { productID });

            return count > 0;
        }

        // ===== ATTRIBUTE =====

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            var data = await connection.QueryAsync<ProductAttribute>(
                "SELECT * FROM ProductAttributes WHERE ProductID=@productID",
                new { productID });

            return data.ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);

            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(
                "SELECT * FROM ProductAttributes WHERE AttributeID=@attributeID",
                new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO ProductAttributes
                          (ProductID,AttributeName,AttributeValue,DisplayOrder)
                           VALUES
                          (@ProductID,@AttributeName,@AttributeValue,@DisplayOrder);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"UPDATE ProductAttributes
                  SET AttributeName=@AttributeName,
                      AttributeValue=@AttributeValue,
                      DisplayOrder=@DisplayOrder
                  WHERE AttributeID=@AttributeID",
                data);

            return rows > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                "DELETE FROM ProductAttributes WHERE AttributeID=@attributeID",
                new { attributeID });

            return rows > 0;
        }

        // ===== PHOTO =====

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            var data = await connection.QueryAsync<ProductPhoto>(
                "SELECT * FROM ProductPhotos WHERE ProductID=@productID",
                new { productID });

            return data.ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);

            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(
                "SELECT * FROM ProductPhotos WHERE PhotoID=@photoID",
                new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO ProductPhotos
                          (ProductID,Photo,Description,DisplayOrder,IsHidden)
                           VALUES
                          (@ProductID,@Photo,@Description,@DisplayOrder,@IsHidden);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"UPDATE ProductPhotos
                  SET Photo=@Photo,
                      Description=@Description,
                      DisplayOrder=@DisplayOrder,
                      IsHidden=@IsHidden
                  WHERE PhotoID=@PhotoID",
                data);

            return rows > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                "DELETE FROM ProductPhotos WHERE PhotoID=@photoID",
                new { photoID });

            return rows > 0;
        }
    }
}