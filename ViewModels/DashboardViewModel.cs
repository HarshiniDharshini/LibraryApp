using LibraryApp.Models;
using System.Collections.Generic;

namespace LibraryApp.ViewModels
{
    public class DashboardViewModel
    {
        public List<User> Users { get; set; } = new();
        public List<Book> Books { get; set; } = new();
        public List<Transaction> Transactions { get; set; } = new(); 

        public User NewUser { get; set; } = new();
        public Book NewBook { get; set; } = new();
    }
}
