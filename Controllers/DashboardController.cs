using Microsoft.AspNetCore.Mvc;
using Npgsql;
using LibraryApp.Models;
using LibraryApp.ViewModels;

namespace LibraryApp.Controllers
{
    public class DashboardController : Controller
    {
        private readonly IConfiguration _config;

        public DashboardController(IConfiguration config)
        {
            _config = config;
        }

        // GET: /Dashboard
        public IActionResult Index()
        {
            var model = new DashboardViewModel
            {
                Users = GetUsers(),
                Books = GetBooks(),
                Transactions = GetTransactions(), 
                NewUser = new User(),
                NewBook = new Book()
            };
            return View(model);
        }

        // POST: Add User
        [HttpPost]
        public IActionResult AddUser(DashboardViewModel model)
        {
            var user = model.NewUser;

            if (string.IsNullOrWhiteSpace(user.Name))
            {
                TempData["Message"] = "⚠️ Name is required!";
                return RedirectToAction("Index");
            }

            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var cmd = new NpgsqlCommand(
                "INSERT INTO users (name, email, phone) VALUES (@n, @e, @p)", conn);

            cmd.Parameters.AddWithValue("n", NpgsqlTypes.NpgsqlDbType.Varchar, user.Name);
            cmd.Parameters.AddWithValue("e", (object?)user.Email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p", (object?)user.Phone ?? DBNull.Value);

            cmd.ExecuteNonQuery();

            TempData["Message"] = "✅ User added successfully!";
            return RedirectToAction("Index");
        }

        // POST: Add Book
        [HttpPost]
        public IActionResult AddBook(DashboardViewModel model)
        {
            var book = model.NewBook;

            if (string.IsNullOrWhiteSpace(book.Title))
            {
                TempData["Message"] = "⚠️ Book title is required!";
                return RedirectToAction("Index");
            }

            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var cmd = new NpgsqlCommand(
                "INSERT INTO books (title, author, isbn, copies_available) VALUES (@t, @a, @i, @c)", conn);

            cmd.Parameters.AddWithValue("t", NpgsqlTypes.NpgsqlDbType.Varchar, book.Title);
            cmd.Parameters.AddWithValue("a", (object?)book.Author ?? DBNull.Value);
            cmd.Parameters.AddWithValue("i", (object?)book.ISBN ?? DBNull.Value);
            cmd.Parameters.AddWithValue("c", NpgsqlTypes.NpgsqlDbType.Integer, book.CopiesAvailable);

            cmd.ExecuteNonQuery();

            TempData["Message"] = "✅ Book added successfully!";
            return RedirectToAction("Index");
        }

        // POST: Issue Book
        [HttpPost]
        public IActionResult IssueBook(int userId, int bookId, DateTime dueDate)
        {
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            using var tran = conn.BeginTransaction();
            try
            {
                // Insert transaction record
                using (var cmd = new NpgsqlCommand(
                    "INSERT INTO transactions (user_id, book_id, issue_date, due_date, status) VALUES (@u, @b, @issue, @due, @status)", conn, tran))
                {
                    cmd.Parameters.AddWithValue("u", NpgsqlTypes.NpgsqlDbType.Integer, userId);
                    cmd.Parameters.AddWithValue("b", NpgsqlTypes.NpgsqlDbType.Integer, bookId);
                    cmd.Parameters.AddWithValue("issue", NpgsqlTypes.NpgsqlDbType.Timestamp, DateTime.Now);
                    cmd.Parameters.AddWithValue("due", NpgsqlTypes.NpgsqlDbType.Date, dueDate);
                    cmd.Parameters.AddWithValue("status", NpgsqlTypes.NpgsqlDbType.Varchar, "Issued"); // ✅ Set status
                    cmd.ExecuteNonQuery();
                }

                // Update book copies
                using (var cmd = new NpgsqlCommand(
                    "UPDATE books SET copies_available = copies_available - 1 WHERE book_id = @b", conn, tran))
                {
                    cmd.Parameters.AddWithValue("b", NpgsqlTypes.NpgsqlDbType.Integer, bookId);
                    cmd.ExecuteNonQuery();
                }

                tran.Commit();
                TempData["Message"] = "✅ Book issued successfully!";
            }
            catch (Exception ex)
            {
                tran.Rollback();
                TempData["Message"] = "⚠️ Failed to issue book! " + ex.Message;
            }

            return RedirectToAction("Index");
        }


        // POST: Return Book
        [HttpPost]
        public IActionResult ReturnBook(int transactionId)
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
                    cmd.Parameters.AddWithValue("tid", NpgsqlTypes.NpgsqlDbType.Integer, transactionId);
                    var result = cmd.ExecuteScalar();
                    if (result != null) bookId = (int)result;
                }

                // Update return date and status
                using (var cmd = new NpgsqlCommand(
                    "UPDATE transactions SET return_date = CURRENT_DATE, status = 'Returned' WHERE transaction_id = @tid", conn, tran))
                {
                    cmd.Parameters.AddWithValue("tid", NpgsqlTypes.NpgsqlDbType.Integer, transactionId);
                    cmd.ExecuteNonQuery();
                }

                // Increase available copies
                using (var cmd = new NpgsqlCommand(
                    "UPDATE books SET copies_available = copies_available + 1 WHERE book_id = @b", conn, tran))
                {
                    cmd.Parameters.AddWithValue("b", NpgsqlTypes.NpgsqlDbType.Integer, bookId);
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

            return RedirectToAction("Index");
        }

        private List<User> GetUsers()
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
            return users;
        }

        private List<Book> GetBooks()
        {
            var books = new List<Book>();
            string connString = _config.GetConnectionString("DefaultConnection");
            using var conn = new NpgsqlConnection(connString);
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT book_id, title, author, isbn, copies_available FROM books", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                books.Add(new Book
                {
                    BookId = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Author = reader.IsDBNull(2) ? null : reader.GetString(2),
                    ISBN = reader.IsDBNull(3) ? null : reader.GetString(3),
                    CopiesAvailable = reader.GetInt32(4)
                });
            }
            return books;
        }

        private List<Transaction> GetTransactions()
        {
            var transactions = new List<Transaction>();
            string connString = _config.GetConnectionString("DefaultConnection");

            using var conn = new NpgsqlConnection(connString);
            conn.Open();

            string sql = @"
        SELECT t.transaction_id, t.user_id, t.book_id, 
               t.issue_date, t.due_date, t.return_date,
               u.name AS user_name, b.title AS book_title
        FROM transactions t
        JOIN users u ON t.user_id = u.user_id
        JOIN books b ON t.book_id = b.book_id";

            using var cmd = new NpgsqlCommand(sql, conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                transactions.Add(new Transaction
                {
                    TransactionId = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    BookId = reader.GetInt32(2),
                    IssueDate = reader.GetDateTime(3),
                    DueDate = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                    ReturnDate = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                    UserName = reader.GetString(6),
                    BookTitle = reader.GetString(7)
                });
            }

            return transactions;
        }

    }
}
