using LibraryApp.Models;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace LibraryApp.Controllers
{
    public class UsersController : Controller
    {
        private readonly IConfiguration _config;

        // Constructor to inject IConfiguration
        public UsersController(IConfiguration config)
        {
            _config = config;
        }

        // GET: /Users/Add
        [HttpGet]
        public IActionResult Add()
        {
            return View();
        }

        // POST: /Users/Add
        [HttpPost]
        public IActionResult Add(User user)
        {
            if (!ModelState.IsValid)
                return View(user);

            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var cmd = new NpgsqlCommand(
                "INSERT INTO users (name, email, phone) VALUES (@n, @e, @p)", conn);
            cmd.Parameters.AddWithValue("n", user.Name);
            cmd.Parameters.AddWithValue("e", (object?)user.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p", (object?)user.Phone ?? DBNull.Value);

            cmd.ExecuteNonQuery();

            TempData["Message"] = "User added successfully!";
            return RedirectToAction("Index", "Dashboard");
        }

        // Optional: List users
        [HttpGet]
        public IActionResult Index()
        {
            var users = new List<User>();
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var cmd = new NpgsqlCommand("SELECT user_id, name, email, phone FROM users", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                users.Add(new User
                {
                    UserId = reader.GetInt32(0),
                    Name = reader.GetString(1),
                    Email = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Phone = reader.IsDBNull(3) ? null : reader.GetString(3)
                });
            }

            return View(users);
        }
    }
}
