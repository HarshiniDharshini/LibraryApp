using Microsoft.AspNetCore.Mvc;
using Npgsql;
using LibraryApp.Models;
using LibraryApp.ViewModels;

namespace LibraryApp.Controllers
{
    public class TransactionsController : Controller
    {
        private readonly IConfiguration _config;

        public TransactionsController(IConfiguration config)
        {
            _config = config;
        }

        // GET: /Transactions/Issue
        [HttpGet]
        public IActionResult Issue()
        {
            var model = new DashboardViewModel
            {
                Users = GetUsers(),
                Books = GetBooks()
            };
            return View(model);
        }

        // POST: /Transactions/Issue
        [HttpPost]
        public IActionResult Issue(int userId, int bookId)
        {
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var tran = conn.BeginTransaction();

            try
            {
                // Insert transaction
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO transactions (user_id, book_id, issue_date) VALUES (@u, @b, CURRENT_DATE)", conn, tran))
                {
                    cmd.Parameters.AddWithValue("u", userId);
                    cmd.Parameters.AddWithValue("b", bookId);
                    cmd.ExecuteNonQuery();
                }

                // Reduce available copies
                using (var cmd = new NpgsqlCommand(
                    "UPDATE books SET copies_available = copies_available - 1 WHERE book_id = @b", conn, tran))
                {
                    cmd.Parameters.AddWithValue("b", bookId);
                    cmd.ExecuteNonQuery();
                }

                tran.Commit();
                TempData["Message"] = "✅ Book issued successfully!";
            }
            catch
            {
                tran.Rollback();
                TempData["Message"] = "⚠️ Failed to issue book!";
            }

            return RedirectToAction("Issue");
        }

        // GET: /Transactions/Return
        [HttpGet]
        public IActionResult Return()
        {
            return View();
        }

        // POST: /Transactions/Return
        [HttpPost]
        public IActionResult Return(int transactionId)
        {
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var tran = conn.BeginTransaction();

            try
            {
                int bookId = 0;

                // Get book_id from transaction
                using (var cmd = new NpgsqlCommand(
                    "SELECT book_id FROM transactions WHERE transaction_id = @tid", conn, tran))
                {
                    cmd.Parameters.AddWithValue("tid", transactionId);
                    var result = cmd.ExecuteScalar();
                    if (result != null) bookId = (int)result;
                }

                // Update return date
                using (var cmd = new NpgsqlCommand(
                    "UPDATE transactions SET return_date = CURRENT_DATE WHERE transaction_id = @tid", conn, tran))
                {
                    cmd.Parameters.AddWithValue("tid", transactionId);
                    cmd.ExecuteNonQuery();
                }

                // Increase available copies
                using (var cmd = new NpgsqlCommand(
                    "UPDATE books SET copies_available = copies_available + 1 WHERE book_id = @b", conn, tran))
                {
                    cmd.Parameters.AddWithValue("b", bookId);
                    cmd.ExecuteNonQuery();
                }

                tran.Commit();
                TempData["Message"] = "✅ Book returned successfully!";
            }
            catch
            {
                tran.Rollback();
                TempData["Message"] = "⚠️ Failed to return book!";
            }

            return RedirectToAction("Return");
        }

        // Helpers
        private List<User> GetUsers()
        {
            var users = new List<User>();
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT user_id, name FROM users", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                users.Add(new User
                {
                    UserId = reader.GetInt32(0),
                    Name = reader.GetString(1)
                });
            }
            return users;
        }

        private List<Book> GetBooks()
        {
            var books = new List<Book>();
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT book_id, title FROM books WHERE copies_available > 0", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                books.Add(new Book
                {
                    BookId = reader.GetInt32(0),
                    Title = reader.GetString(1)
                });
            }
            return books;
        }
    }
}
