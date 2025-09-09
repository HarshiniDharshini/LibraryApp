using LibraryApp.Models;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace LibraryApp.Controllers
{
    public class BooksController : Controller
    {
        private readonly IConfiguration _config;

        public BooksController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Index()
        {
            var books = new List<Book>();
            using var conn = new NpgsqlConnection(_config.GetConnectionString("DefaultConnection"));
            conn.Open();
            using var cmd = new NpgsqlCommand("SELECT * FROM books", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                books.Add(new Book
                {
                    BookId = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Author = reader.GetString(2),
                    ISBN = reader.GetString(3),
                    CopiesAvailable = reader.GetInt32(4)
                });
            }
            return View(books);
        }
    }
}
