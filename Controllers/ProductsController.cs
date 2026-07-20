using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SuuqHubAPI.Data;
using SuuqHubAPI.Models;

namespace SuuqHubAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly DatabaseHelper _db;

        public ProductsController(DatabaseHelper db)
        {
            _db = db;
        }

        // ─── GET ALL PRODUCTS ───────────────────────────────────────────────
        [HttpGet]
        public IActionResult GetAll()
        {
            var products = new List<Product>();
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand("SELECT * FROM Products ORDER BY CreatedAt DESC", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                products.Add(MapProduct(reader));
            }
            return Ok(products);
        }

        // ─── GET PRODUCT BY ID ──────────────────────────────────────────────
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand("SELECT * FROM Products WHERE ProductId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return NotFound(new { message = "Product not found" });
            return Ok(MapProduct(reader));
        }

        // ─── SEARCH PRODUCTS BY NAME OR CATEGORY ───────────────────────────
        [HttpGet("search")]
        public IActionResult Search([FromQuery] string keyword)
        {
            var products = new List<Product>();
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(
                "SELECT * FROM Products WHERE Name LIKE @kw OR Category LIKE @kw", conn);
            cmd.Parameters.AddWithValue("@kw", $"%{keyword}%");
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) products.Add(MapProduct(reader));
            return Ok(products);
        }

        // ─── POST CREATE PRODUCT ────────────────────────────────────────────
        [HttpPost]
        public IActionResult Create([FromBody] Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name))
                return BadRequest(new { message = "Product name is required" });

            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(@"
                INSERT INTO Products (Name, Description, Price, Category, Stock, ImageUrl)
                VALUES (@Name, @Desc, @Price, @Category, @Stock, @ImageUrl);
                SELECT SCOPE_IDENTITY();", conn);

            cmd.Parameters.AddWithValue("@Name",     product.Name);
            cmd.Parameters.AddWithValue("@Desc",     (object?)product.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Price",    product.Price);
            cmd.Parameters.AddWithValue("@Category", product.Category);
            cmd.Parameters.AddWithValue("@Stock",    product.Stock);
            cmd.Parameters.AddWithValue("@ImageUrl", (object?)product.ImageUrl ?? DBNull.Value);

            var newId = Convert.ToInt32(cmd.ExecuteScalar());
            product.ProductId = newId;
            return CreatedAtAction(nameof(GetById), new { id = newId }, product);
        }

        // ─── PUT UPDATE PRODUCT ─────────────────────────────────────────────
        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] Product product)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(@"
                UPDATE Products
                SET Name=@Name, Description=@Desc, Price=@Price,
                    Category=@Category, Stock=@Stock, ImageUrl=@ImageUrl
                WHERE ProductId=@Id", conn);

            cmd.Parameters.AddWithValue("@Id",       id);
            cmd.Parameters.AddWithValue("@Name",     product.Name);
            cmd.Parameters.AddWithValue("@Desc",     (object?)product.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Price",    product.Price);
            cmd.Parameters.AddWithValue("@Category", product.Category);
            cmd.Parameters.AddWithValue("@Stock",    product.Stock);
            cmd.Parameters.AddWithValue("@ImageUrl", (object?)product.ImageUrl ?? DBNull.Value);

            int rows = cmd.ExecuteNonQuery();
            if (rows == 0) return NotFound(new { message = "Product not found" });
            return Ok(new { message = "Product updated successfully" });
        }

        // ─── DELETE PRODUCT ─────────────────────────────────────────────────
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand("DELETE FROM Products WHERE ProductId = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            int rows = cmd.ExecuteNonQuery();
            if (rows == 0) return NotFound(new { message = "Product not found" });
            return Ok(new { message = "Product deleted successfully" });
        }

        // ─── HELPER ─────────────────────────────────────────────────────────
        private static Product MapProduct(SqlDataReader r) => new()
        {
            ProductId   = (int)r["ProductId"],
            Name        = r["Name"].ToString()!,
            Description = r["Description"] as string,
            Price       = (decimal)r["Price"],
            Category    = r["Category"].ToString()!,
            Stock       = (int)r["Stock"],
            ImageUrl    = r["ImageUrl"] as string,
            CreatedAt   = (DateTime)r["CreatedAt"],
        };
    }
}
