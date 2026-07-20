using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SuuqHubAPI.Data;
using SuuqHubAPI.Models;

namespace SuuqHubAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly DatabaseHelper _db;

        public UsersController(DatabaseHelper db)
        {
            _db = db;
        }

        // ─── GET ALL USERS ───────────────────────────────────────────────────
        [HttpGet]
        public IActionResult GetAll()
        {
            var users = new List<User>();
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(
                "SELECT UserId, FullName, Email, Role, CreatedAt FROM Users", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read()) users.Add(MapUser(reader));
            return Ok(users);
        }

        // ─── GET USER BY ID ──────────────────────────────────────────────────
        [HttpGet("{id}")]
        public IActionResult GetById(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(
                "SELECT UserId, FullName, Email, Role, CreatedAt FROM Users WHERE UserId=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return NotFound(new { message = "User not found" });
            return Ok(MapUser(reader));
        }

        // ─── POST LOGIN ──────────────────────────────────────────────────────
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest req)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(
                "SELECT UserId, FullName, Email, Role, CreatedAt FROM Users WHERE Email=@Email AND Password=@Password", conn);
            cmd.Parameters.AddWithValue("@Email",    req.Email);
            cmd.Parameters.AddWithValue("@Password", req.Password);
            using var reader = cmd.ExecuteReader();
            if (!reader.Read()) return Unauthorized(new { message = "Invalid email or password" });
            return Ok(MapUser(reader));
        }

        // ─── POST REGISTER ───────────────────────────────────────────────────
        [HttpPost("register")]
        public IActionResult Register([FromBody] User user)
        {
            using var conn = _db.GetConnection();
            conn.Open();

            // Check duplicate email
            var checkCmd = new SqlCommand(
                "SELECT COUNT(*) FROM Users WHERE Email=@Email", conn);
            checkCmd.Parameters.AddWithValue("@Email", user.Email);
            int exists = (int)checkCmd.ExecuteScalar();
            if (exists > 0)
                return BadRequest(new { message = "Email already registered" });

            var cmd = new SqlCommand(@"
                INSERT INTO Users (FullName, Email, Password, Role)
                VALUES (@FullName, @Email, @Password, @Role);
                SELECT SCOPE_IDENTITY();", conn);

            cmd.Parameters.AddWithValue("@FullName", user.FullName);
            cmd.Parameters.AddWithValue("@Email",    user.Email);
            cmd.Parameters.AddWithValue("@Password", user.Password);
            cmd.Parameters.AddWithValue("@Role",     "Customer");

            var newId = Convert.ToInt32(cmd.ExecuteScalar());
            user.UserId = newId;
            user.Password = "***";
            return CreatedAtAction(nameof(GetById), new { id = newId }, user);
        }

        // ─── PUT UPDATE USER ─────────────────────────────────────────────────
        [HttpPut("{id}")]
        public IActionResult Update(int id, [FromBody] User user)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand(@"
                UPDATE Users SET FullName=@FullName, Email=@Email
                WHERE UserId=@Id", conn);
            cmd.Parameters.AddWithValue("@Id",       id);
            cmd.Parameters.AddWithValue("@FullName", user.FullName);
            cmd.Parameters.AddWithValue("@Email",    user.Email);
            int rows = cmd.ExecuteNonQuery();
            if (rows == 0) return NotFound(new { message = "User not found" });
            return Ok(new { message = "User updated successfully" });
        }

        // ─── DELETE USER ─────────────────────────────────────────────────────
        [HttpDelete("{id}")]
        public IActionResult Delete(int id)
        {
            using var conn = _db.GetConnection();
            conn.Open();
            var cmd = new SqlCommand("DELETE FROM Users WHERE UserId=@Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            int rows = cmd.ExecuteNonQuery();
            if (rows == 0) return NotFound(new { message = "User not found" });
            return Ok(new { message = "User deleted successfully" });
        }

        // ─── HELPER ──────────────────────────────────────────────────────────
        private static User MapUser(SqlDataReader r) => new()
        {
            UserId    = (int)r["UserId"],
            FullName  = r["FullName"].ToString()!,
            Email     = r["Email"].ToString()!,
            Role      = r["Role"].ToString()!,
            CreatedAt = (DateTime)r["CreatedAt"],
        };
    }

    public record LoginRequest(string Email, string Password);
}
