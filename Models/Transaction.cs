namespace LibraryApp.Models
{
    public class Transaction
    {
        public int TransactionId { get; set; }
        public int UserId { get; set; }
        public int BookId { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }

        // Extra fields for display
        public string? UserName { get; set; }
        public string? BookTitle { get; set; }
    }
}
