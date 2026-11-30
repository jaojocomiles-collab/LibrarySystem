namespace LibrarySystem.Models
{
    public class Loan
    {
        public int Id { get; set; }
        public int BookId { get; set; }
        public int MemberId { get; set; }
        public DateTime BorrowedOn { get; set; }
        public DateTime DueOn { get; set; }
        public DateTime? ReturnedOn { get; set; }   // null = still borrowed
        public decimal FinePaid { get; set; }       // fine charged when returned
    }
}
