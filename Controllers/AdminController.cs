using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace LibraryApp.Controllers
{
    public class AdminController : Controller
    {
        private readonly IConfiguration _config;

        public AdminController(IConfiguration config)
        {
            _config = config;
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public IActionResult Login(string username, string password)
        {
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var cmd = new NpgsqlCommand("SELECT COUNT(*) FROM admins WHERE username=@u AND password=@p", conn);
            cmd.Parameters.AddWithValue("u", username);
            cmd.Parameters.AddWithValue("p", password);
            var count = (long)cmd.ExecuteScalar();

            if (count > 0)
            {
                TempData["Message"] = "Login successful!";
                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.Error = "Invalid username or password.";
            return View();
        }
    }
}
