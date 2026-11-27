using ChudoObuvApp.Models;
using Npgsql;
using NpgsqlTypes;

namespace ChudoObuvApp.Services
{
    public class DatabaseService
    {
        private readonly SettingsService _settingsService;

        public DatabaseService(SettingsService settingsService)
        {
            _settingsService = settingsService;
        }

        private string GetConnectionString()
        {
            AppSettings settings = _settingsService.LoadSettings();
            return _settingsService.BuildConnectionString(settings.Database);
        }

        public async Task TestConnectionAsync(DatabaseSettings? customSettings = null)
        {
            string connectionString = customSettings != null
                ? _settingsService.BuildConnectionString(customSettings)
                : GetConnectionString();

            await using NpgsqlConnection connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            const string sql = "SELECT COUNT(*) FROM products;";
            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            await command.ExecuteScalarAsync();
        }

        public async Task<UserAccount?> AuthenticateByLoginAsync(string login)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            const string sql = @"
                SELECT u.id, u.last_name, u.first_name, u.middle_name, u.login, u.role_id, r.name
                FROM users u
                JOIN roles r ON r.id = u.role_id
                WHERE LOWER(TRIM(u.login)) = LOWER(TRIM(@login))
                LIMIT 1;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login.Trim());

            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            string roleName = reader.GetString(6);
            return new UserAccount
            {
                Id = reader.GetInt32(0),
                LastName = reader.GetString(1),
                FirstName = reader.GetString(2),
                MiddleName = reader.IsDBNull(3) ? null : reader.GetString(3),
                Login = reader.GetString(4),
                RoleId = reader.GetInt32(5),
                RoleName = roleName,
                RoleType = MapRoleType(roleName)
            };
        }

        public async Task<List<CategoryItem>> GetCategoriesAsync()
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            const string sql = @"
                SELECT id, name
                FROM categories
                ORDER BY name;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            List<CategoryItem> result = new List<CategoryItem>();
            while (await reader.ReadAsync())
            {
                result.Add(new CategoryItem
                {
                    Id = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }

            return result;
        }

        public async Task<List<UserAccount>> GetAllUsersAsync()
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            const string sql = @"
                SELECT u.id, u.last_name, u.first_name, u.middle_name, u.login, u.role_id, r.name
                FROM users u
                JOIN roles r ON r.id = u.role_id
                ORDER BY u.last_name, u.first_name, u.middle_name;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            List<UserAccount> users = new List<UserAccount>();
            while (await reader.ReadAsync())
            {
                string roleName = reader.GetString(6);
                users.Add(new UserAccount
                {
                    Id = reader.GetInt32(0),
                    LastName = reader.GetString(1),
                    FirstName = reader.GetString(2),
                    MiddleName = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Login = reader.GetString(4),
                    RoleId = reader.GetInt32(5),
                    RoleName = roleName,
                    RoleType = MapRoleType(roleName)
                });
            }

            return users;
        }

        public async Task<List<ProductCatalogItem>> GetCatalogProductsAsync(DateTime calculationDate)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            HashSet<int> orderedPrevMonthProductIds = await LoadPreviousMonthOrderedProductIdsAsync(
                connection,
                calculationDate);
            Dictionary<int, List<SizeStockItem>> stockByProduct = await LoadStockByProductAsync(connection);

            const string sql = @"
                SELECT
                    p.id,
                    p.category_id,
                    c.name AS category_name,
                    p.subcategory_id,
                    sc.name AS subcategory_name,
                    p.manufacturer_id,
                    m.name AS manufacturer_name,
                    p.name,
                    p.image_path,
                    COALESCE(p.description, ''),
                    COALESCE(p.composition, ''),
                    p.price
                FROM products p
                JOIN categories c ON c.id = p.category_id
                JOIN subcategories sc ON sc.id = p.subcategory_id
                JOIN manufacturers m ON m.id = p.manufacturer_id
                ORDER BY p.id;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            List<ProductCatalogItem> products = new List<ProductCatalogItem>();
            while (await reader.ReadAsync())
            {
                int productId = reader.GetInt32(0);
                decimal basePrice = reader.GetDecimal(11);
                string? imagePath = reader.IsDBNull(8) ? null : reader.GetString(8);

                List<SizeStockItem> sizesForProduct = stockByProduct.TryGetValue(productId, out List<SizeStockItem>? list)
                    ? list
                    : new List<SizeStockItem>();

                products.Add(BuildProductItem(
                    reader,
                    productId,
                    basePrice,
                    imagePath,
                    sizesForProduct,
                    orderedPrevMonthProductIds));
            }

            return products;
        }

        public async Task<ProductCatalogItem?> GetProductDetailsAsync(int productId, DateTime calculationDate)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            HashSet<int> orderedPrevMonthProductIds = await LoadPreviousMonthOrderedProductIdsAsync(
                connection,
                calculationDate);
            Dictionary<int, List<SizeStockItem>> stockByProduct = await LoadStockByProductAsync(
                connection,
                productId);

            const string sql = @"
                SELECT
                    p.id,
                    p.category_id,
                    c.name AS category_name,
                    p.subcategory_id,
                    sc.name AS subcategory_name,
                    p.manufacturer_id,
                    m.name AS manufacturer_name,
                    p.name,
                    p.image_path,
                    COALESCE(p.description, ''),
                    COALESCE(p.composition, ''),
                    p.price
                FROM products p
                JOIN categories c ON c.id = p.category_id
                JOIN subcategories sc ON sc.id = p.subcategory_id
                JOIN manufacturers m ON m.id = p.manufacturer_id
                WHERE p.id = @productId;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@productId", productId);

            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            decimal basePrice = reader.GetDecimal(11);
            string? imagePath = reader.IsDBNull(8) ? null : reader.GetString(8);

            List<SizeStockItem> sizesForProduct = stockByProduct.TryGetValue(productId, out List<SizeStockItem>? list)
                ? list
                : new List<SizeStockItem>();

            return BuildProductItem(
                reader,
                productId,
                basePrice,
                imagePath,
                sizesForProduct,
                orderedPrevMonthProductIds);
        }

        public async Task<int> CreateOrderAsync(
            int userId,
            DateTime orderDate,
            IReadOnlyList<CartOrderItem> items)
        {
            if (items.Count == 0)
            {
                throw new InvalidOperationException("Невозможно оформить пустой заказ.");
            }

            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

            try
            {
                // Блокируем строки остатков на время проверки и списания, чтобы не допустить отрицательного остатка
                foreach (CartOrderItem item in items)
                {
                    const string checkStockSql = @"
                        SELECT available_quantity
                        FROM stock_items
                        WHERE id = @stockItemId
                        FOR UPDATE;";

                    await using NpgsqlCommand checkCmd = new NpgsqlCommand(checkStockSql, connection, transaction);
                    checkCmd.Parameters.AddWithValue("@stockItemId", item.StockItemId);

                    object? scalar = await checkCmd.ExecuteScalarAsync();
                    if (scalar == null)
                    {
                        throw new InvalidOperationException(
                            $"Товарная позиция «{item.ProductName}» (размер {item.SizeDisplay}) не найдена на складе.");
                    }

                    int availableQty = Convert.ToInt32(scalar);
                    if (item.Quantity <= 0)
                    {
                        throw new InvalidOperationException(
                            $"Количество для модели «{item.ProductName}» должно быть больше нуля.");
                    }

                    if (item.Quantity > availableQty)
                    {
                        throw new InvalidOperationException(
                            $"Недостаточно пар для модели «{item.ProductName}» (размер {item.SizeDisplay}): доступно {availableQty} шт., запрошено {item.Quantity} шт.");
                    }
                }

                const string nextNumberSql = "SELECT COALESCE(MAX(order_number), 0) + 1 FROM orders;";
                await using NpgsqlCommand numberCmd = new NpgsqlCommand(nextNumberSql, connection, transaction);
                int nextOrderNumber = Convert.ToInt32(await numberCmd.ExecuteScalarAsync());

                const string insertOrderSql = @"
                    INSERT INTO orders (order_number, order_date, user_id)
                    VALUES (@orderNumber, @orderDate, @userId)
                    RETURNING id;";

                await using NpgsqlCommand insertOrderCmd = new NpgsqlCommand(insertOrderSql, connection, transaction);
                insertOrderCmd.Parameters.AddWithValue("@orderNumber", nextOrderNumber);
                insertOrderCmd.Parameters.Add("@orderDate", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(orderDate);
                insertOrderCmd.Parameters.AddWithValue("@userId", userId);

                int newOrderId = Convert.ToInt32(await insertOrderCmd.ExecuteScalarAsync());

                foreach (CartOrderItem item in items)
                {
                    const string insertItemSql = @"
                        INSERT INTO order_items (order_id, stock_item_id, quantity, unit_price)
                        VALUES (@orderId, @stockItemId, @quantity, @unitPrice);";

                    await using NpgsqlCommand insertItemCmd = new NpgsqlCommand(insertItemSql, connection, transaction);
                    insertItemCmd.Parameters.AddWithValue("@orderId", newOrderId);
                    insertItemCmd.Parameters.AddWithValue("@stockItemId", item.StockItemId);
                    insertItemCmd.Parameters.AddWithValue("@quantity", item.Quantity);
                    insertItemCmd.Parameters.AddWithValue("@unitPrice", item.UnitPrice);
                    await insertItemCmd.ExecuteNonQueryAsync();

                    const string updateStockSql = @"
                        UPDATE stock_items
                        SET available_quantity = available_quantity - @quantity
                        WHERE id = @stockItemId;";

                    await using NpgsqlCommand updateStockCmd = new NpgsqlCommand(updateStockSql, connection, transaction);
                    updateStockCmd.Parameters.AddWithValue("@quantity", item.Quantity);
                    updateStockCmd.Parameters.AddWithValue("@stockItemId", item.StockItemId);
                    await updateStockCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                return nextOrderNumber;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<OrderSummary>> GetOrdersAsync()
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            const string sql = @"
                SELECT
                    o.id,
                    o.order_number,
                    o.order_date,
                    o.user_id,
                    TRIM(u.last_name || ' ' || u.first_name || COALESCE(' ' || u.middle_name, '')) AS customer_name,
                    COALESCE(SUM(oi.quantity * oi.unit_price), 0) AS total_amount,
                    COUNT(oi.id) AS items_count
                FROM orders o
                JOIN users u ON u.id = o.user_id
                LEFT JOIN order_items oi ON oi.order_id = o.id
                GROUP BY o.id, o.order_number, o.order_date, o.user_id, u.last_name, u.first_name, u.middle_name
                ORDER BY o.order_date DESC, o.order_number DESC;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            List<OrderSummary> orders = new List<OrderSummary>();
            while (await reader.ReadAsync())
            {
                DateOnly orderDate = reader.GetFieldValue<DateOnly>(2);
                orders.Add(new OrderSummary
                {
                    Id = reader.GetInt32(0),
                    OrderNumber = reader.GetInt32(1),
                    OrderDate = orderDate.ToDateTime(TimeOnly.MinValue),
                    UserId = reader.GetInt32(3),
                    CustomerFullName = reader.GetString(4),
                    TotalAmount = reader.GetDecimal(5),
                    ItemsCount = reader.GetInt32(6)
                });
            }

            return orders;
        }

        public async Task<List<OrderDetailItem>> GetOrderItemsAsync(int orderId)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            const string sql = @"
                SELECT
                    oi.id,
                    oi.order_id,
                    oi.stock_item_id,
                    p.name AS product_name,
                    m.name AS manufacturer_name,
                    s.size_value,
                    oi.quantity,
                    oi.unit_price
                FROM order_items oi
                JOIN stock_items si ON si.id = oi.stock_item_id
                JOIN products p ON p.id = si.product_id
                JOIN manufacturers m ON m.id = p.manufacturer_id
                JOIN sizes s ON s.id = si.size_id
                WHERE oi.order_id = @orderId
                ORDER BY oi.id;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@orderId", orderId);

            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            List<OrderDetailItem> items = new List<OrderDetailItem>();
            while (await reader.ReadAsync())
            {
                items.Add(new OrderDetailItem
                {
                    Id = reader.GetInt32(0),
                    OrderId = reader.GetInt32(1),
                    StockItemId = reader.GetInt32(2),
                    ProductName = reader.GetString(3),
                    ManufacturerName = reader.GetString(4),
                    SizeValue = reader.GetDecimal(5),
                    Quantity = reader.GetInt32(6),
                    UnitPrice = reader.GetDecimal(7)
                });
            }

            return items;
        }

        public async Task UpdateOrderDateAsync(int orderId, DateTime newDate)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();

            const string sql = @"
                UPDATE orders
                SET order_date = @orderDate
                WHERE id = @orderId;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add("@orderDate", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(newDate);
            command.Parameters.AddWithValue("@orderId", orderId);

            await command.ExecuteNonQueryAsync();
        }

        public async Task DeleteOrderItemAsync(int orderId, int orderItemId)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

            try
            {
                const string selectSql = @"
                    SELECT stock_item_id, quantity
                    FROM order_items
                    WHERE id = @orderItemId AND order_id = @orderId
                    FOR UPDATE;";

                int stockItemId;
                int quantity;

                await using (NpgsqlCommand selectCmd = new NpgsqlCommand(selectSql, connection, transaction))
                {
                    selectCmd.Parameters.AddWithValue("@orderItemId", orderItemId);
                    selectCmd.Parameters.AddWithValue("@orderId", orderId);

                    await using NpgsqlDataReader reader = await selectCmd.ExecuteReaderAsync();
                    if (!await reader.ReadAsync())
                    {
                        throw new InvalidOperationException("Позиция заказа не найдена в базе данных.");
                    }

                    stockItemId = reader.GetInt32(0);
                    quantity = reader.GetInt32(1);
                }

                // Возвращаем списанное количество обратно на склад
                const string restoreSql = @"
                    UPDATE stock_items
                    SET available_quantity = available_quantity + @quantity
                    WHERE id = @stockItemId;";

                await using (NpgsqlCommand restoreCmd = new NpgsqlCommand(restoreSql, connection, transaction))
                {
                    restoreCmd.Parameters.AddWithValue("@quantity", quantity);
                    restoreCmd.Parameters.AddWithValue("@stockItemId", stockItemId);
                    await restoreCmd.ExecuteNonQueryAsync();
                }

                const string deleteSql = "DELETE FROM order_items WHERE id = @orderItemId;";
                await using (NpgsqlCommand deleteCmd = new NpgsqlCommand(deleteSql, connection, transaction))
                {
                    deleteCmd.Parameters.AddWithValue("@orderItemId", orderItemId);
                    await deleteCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task DeleteOrderAsync(int orderId)
        {
            await using NpgsqlConnection connection = new NpgsqlConnection(GetConnectionString());
            await connection.OpenAsync();
            await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

            try
            {
                const string selectItemsSql = @"
                    SELECT stock_item_id, quantity
                    FROM order_items
                    WHERE order_id = @orderId
                    FOR UPDATE;";

                List<(int StockItemId, int Quantity)> itemsToRestore = new List<(int, int)>();
                await using (NpgsqlCommand selectCmd = new NpgsqlCommand(selectItemsSql, connection, transaction))
                {
                    selectCmd.Parameters.AddWithValue("@orderId", orderId);
                    await using NpgsqlDataReader reader = await selectCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        itemsToRestore.Add((reader.GetInt32(0), reader.GetInt32(1)));
                    }
                }

                foreach ((int stockItemId, int quantity) in itemsToRestore)
                {
                    const string restoreSql = @"
                        UPDATE stock_items
                        SET available_quantity = available_quantity + @quantity
                        WHERE id = @stockItemId;";

                    await using NpgsqlCommand restoreCmd = new NpgsqlCommand(restoreSql, connection, transaction);
                    restoreCmd.Parameters.AddWithValue("@quantity", quantity);
                    restoreCmd.Parameters.AddWithValue("@stockItemId", stockItemId);
                    await restoreCmd.ExecuteNonQueryAsync();
                }

                const string deleteOrderSql = "DELETE FROM orders WHERE id = @orderId;";
                await using (NpgsqlCommand deleteCmd = new NpgsqlCommand(deleteOrderSql, connection, transaction))
                {
                    deleteCmd.Parameters.AddWithValue("@orderId", orderId);
                    await deleteCmd.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static ProductCatalogItem BuildProductItem(
            NpgsqlDataReader reader,
            int productId,
            decimal basePrice,
            string? imagePath,
            List<SizeStockItem> sizesForProduct,
            HashSet<int> orderedPrevMonthProductIds)
        {
            int totalStock = sizesForProduct.Sum(item => item.AvailableQuantity);
            bool hasOrdersInPreviousMonth = orderedPrevMonthProductIds.Contains(productId);
            int discountPercent = DiscountCalculator.CalculateDiscountPercent(hasOrdersInPreviousMonth);
            decimal finalPrice = DiscountCalculator.CalculateDiscountedPrice(basePrice, discountPercent);

            List<decimal> productSizeRange = sizesForProduct
                .Select(item => item.SizeValue)
                .Distinct()
                .OrderBy(size => size)
                .ToList();

            return new ProductCatalogItem
            {
                Id = productId,
                CategoryId = reader.GetInt32(1),
                CategoryName = reader.GetString(2),
                SubcategoryId = reader.GetInt32(3),
                SubcategoryName = reader.GetString(4),
                ManufacturerId = reader.GetInt32(5),
                ManufacturerName = reader.GetString(6),
                Name = reader.GetString(7),
                ImagePath = imagePath,
                DisplayImagePath = ImagePathResolver.ResolveProductImagePath(imagePath),
                Description = reader.GetString(9),
                Composition = reader.GetString(10),
                BasePrice = basePrice,
                DiscountPercent = discountPercent,
                FinalPrice = finalPrice,
                TotalStockQuantity = totalStock,
                StockStatusText = DiscountCalculator.GetStockStatusText(totalStock),
                IsLowStockHighlight = DiscountCalculator.IsLowStockHighlight(totalStock),
                AvailableSizes = sizesForProduct,
                AllSizeRange = productSizeRange
            };
        }

        private static async Task<HashSet<int>> LoadPreviousMonthOrderedProductIdsAsync(
            NpgsqlConnection connection,
            DateTime calculationDate)
        {
            (DateTime startDate, DateTime endDate) = DiscountCalculator.GetPreviousCalendarMonthRange(calculationDate);

            const string sql = @"
                SELECT DISTINCT si.product_id
                FROM order_items oi
                JOIN orders o ON o.id = oi.order_id
                JOIN stock_items si ON si.id = oi.stock_item_id
                WHERE o.order_date BETWEEN @startDate AND @endDate;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            command.Parameters.Add("@startDate", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(startDate);
            command.Parameters.Add("@endDate", NpgsqlDbType.Date).Value = DateOnly.FromDateTime(endDate);

            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            HashSet<int> productIds = new HashSet<int>();
            while (await reader.ReadAsync())
            {
                productIds.Add(reader.GetInt32(0));
            }

            return productIds;
        }

        private static async Task<Dictionary<int, List<SizeStockItem>>> LoadStockByProductAsync(
            NpgsqlConnection connection,
            int? productIdFilter = null)
        {
            string sql = @"
                SELECT
                    si.product_id,
                    si.id,
                    si.size_id,
                    s.size_value,
                    si.available_quantity
                FROM stock_items si
                JOIN sizes s ON s.id = si.size_id";

            if (productIdFilter.HasValue)
            {
                sql += " WHERE si.product_id = @productId";
            }

            sql += " ORDER BY s.size_value;";

            await using NpgsqlCommand command = new NpgsqlCommand(sql, connection);
            if (productIdFilter.HasValue)
            {
                command.Parameters.AddWithValue("@productId", productIdFilter.Value);
            }

            await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();

            Dictionary<int, List<SizeStockItem>> grouped = new Dictionary<int, List<SizeStockItem>>();
            while (await reader.ReadAsync())
            {
                int productId = reader.GetInt32(0);
                if (!grouped.TryGetValue(productId, out List<SizeStockItem>? list))
                {
                    list = new List<SizeStockItem>();
                    grouped[productId] = list;
                }

                list.Add(new SizeStockItem
                {
                    StockItemId = reader.GetInt32(1),
                    SizeId = reader.GetInt32(2),
                    SizeValue = reader.GetDecimal(3),
                    AvailableQuantity = reader.GetInt32(4)
                });
            }

            return grouped;
        }

        private static UserRoleType MapRoleType(string roleName)
        {
            string normalized = roleName.Trim().ToLowerInvariant();
            if (normalized.Contains("администратор"))
            {
                return UserRoleType.Administrator;
            }

            if (normalized.Contains("менеджер"))
            {
                return UserRoleType.Manager;
            }

            return UserRoleType.AuthorizedClient;
        }
    }
}
