using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SuuqHubAPI.Data;
using SuuqHubAPI.Models;

namespace SuuqHubAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly DatabaseHelper _db;

        public OrdersController(DatabaseHelper db)
        {
            _db = db;
        }

        // ─── GET ALL ORDERS ──────────────────────────────────────────────────
        [HttpGet]
        public IActionResult GetAll()
        {
            var orders = new List<Order>();
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand("SELECT * FROM Orders ORDER BY CreatedAt DESC", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) orders.Add(MapOrder(reader));
            return Ok(orders);
        }

        // ─── GET ORDERS BY USER ──────────────────────────────────────────────
        [HttpGet("user/{userId}")]
        public IActionResult GetByUser(int userId)
        {
            var orders = new List<Order>();
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(
                "SELECT * FROM Orders WHERE UserId=@UserId ORDER BY CreatedAt DESC", conn);
            cmd.Parameters.AddWithValue("@UserId", userId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) orders.Add(MapOrder(reader));
            return Ok(orders);
        }

        // ─── GET ORDER BY ID WITH ITEMS ──────────────────────────────────────
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            // Get order
            var orderCmd = new SqlCommand("SELECT * FROM Orders WHERE OrderId=@Id", conn);
            orderCmd.Parameters.AddWithValue("@Id", id);
            using var orderReader = orderCmd.ExecuteReader();
            if (!orderReader.Read()) return NotFound(new { message = "Order not found" });
            var order = MapOrder(orderReader);
            orderReader.Close();

            // Get order items
            var itemCmd = new SqlCommand(@"
                SELECT oi.*, p.Name AS ProductName
                FROM OrderItems oi
                JOIN Products p ON oi.ProductId = p.ProductId
                WHERE oi.OrderId = @Id", conn);
            itemCmd.Parameters.AddWithValue("@Id", id);
            using var itemReader = itemCmd.ExecuteReader();
            while (itemReader.Read())
            {
                order.Items.Add(new OrderItem
                {
                    OrderItemId = (int)itemReader["OrderItemId"],
                    OrderId     = (int)itemReader["OrderId"],
                    ProductId   = (int)itemReader["ProductId"],
                    ProductName = itemReader["ProductName"].ToString()!,
                    Quantity    = (int)itemReader["Quantity"],
                    UnitPrice   = (decimal)itemReader["UnitPrice"],
                });
            }
            return Ok(order);
        }

        // ─── POST CREATE ORDER ───────────────────────────────────────────────
        [HttpPost]
        public IActionResult Create([FromBody] Order order)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            using var transaction = conn.BeginTransaction();
            try
            {
                // Insert order
                var cmd = new SqlCommand(@"
                    INSERT INTO Orders
                        (UserId, FullName, DeliveryAddress, City, Phone, PaymentMethod, TotalAmount, Status)
                    VALUES
                        (@UserId, @FullName, @Address, @City, @Phone, @Payment, @Total, 'Pending');
                    SELECT SCOPE_IDENTITY();", conn, transaction);

                cmd.Parameters.AddWithValue("@UserId",  order.UserId);
                cmd.Parameters.AddWithValue("@FullName", order.FullName);
                cmd.Parameters.AddWithValue("@Address",  order.DeliveryAddress);
                cmd.Parameters.AddWithValue("@City",     order.City);
                cmd.Parameters.AddWithValue("@Phone",    order.Phone);
                cmd.Parameters.AddWithValue("@Payment",  order.PaymentMethod);
                cmd.Parameters.AddWithValue("@Total",    order.TotalAmount);

                int orderId = Convert.ToInt32(cmd.ExecuteScalar());

                // Insert order items
                foreach (var item in order.Items)
                {
                    var itemCmd = new SqlCommand(@"
                        INSERT INTO OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                        VALUES (@OrderId, @ProductId, @Qty, @Price)", conn, transaction);
                    itemCmd.Parameters.AddWithValue("@OrderId",   orderId);
                    itemCmd.Parameters.AddWithValue("@ProductId", item.ProductId);
                    itemCmd.Parameters.AddWithValue("@Qty",       item.Quantity);
                    itemCmd.Parameters.AddWithValue("@Price",     item.UnitPrice);
                    itemCmd.ExecuteNonQuery();
                }

                transaction.Commit();
                order.OrderId = orderId;
                return CreatedAtAction(nameof(GetById), new { id = orderId }, order);
            }
            catch
            {
                transaction.Rollback();
                return StatusCode(500, new { message = "Failed to create order" });
            }
        }

        // ─── PUT UPDATE ORDER STATUS ─────────────────────────────────────────
        [HttpPut("{id}/status")]
        public IActionResult UpdateStatus(int id, [FromBody] string status)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(
                "UPDATE Orders SET Status=@Status WHERE OrderId=@Id", conn);
            cmd.Parameters.AddWithValue("@Status", status);
            cmd.Parameters.AddWithValue("@Id",     id);
            int rows = cmd.ExecuteNonQuery();
            if (rows == 0) return NotFound(new { message = "Order not found" });
            return Ok(new { message = "Order status updated" });
        }

        // ─── DELETE ORDER ────────────────────────────────────────────────────
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            // Delete items first (foreign key)
            var delItems = new SqlCommand(
                "DELETE FROM OrderItems WHERE OrderId=@Id", conn);
            delItems.Parameters.AddWithValue("@Id", id);
            delItems.ExecuteNonQuery();

            var delOrder = new SqlCommand(
                "DELETE FROM Orders WHERE OrderId=@Id", conn);
            delOrder.Parameters.AddWithValue("@Id", id);
            int rows = delOrder.ExecuteNonQuery();
            if (rows == 0) return NotFound(new { message = "Order not found" });
            return Ok(new { message = "Order deleted successfully" });
        }

        // ─── HELPER ──────────────────────────────────────────────────────────
        private static Order MapOrder(SqlDataReader r) => new()
        {
            OrderId         = (int)r["OrderId"],
            UserId          = (int)r["UserId"],
            FullName        = r["FullName"].ToString()!,
            DeliveryAddress = r["DeliveryAddress"].ToString()!,
            City            = r["City"].ToString()!,
            Phone           = r["Phone"].ToString()!,
            PaymentMethod   = r["PaymentMethod"].ToString()!,
            TotalAmount     = (decimal)r["TotalAmount"],
            Status          = r["Status"].ToString()!,
            CreatedAt       = (DateTime)r["CreatedAt"],
        };
    }
}
