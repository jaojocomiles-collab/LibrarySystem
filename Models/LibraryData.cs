namespace LibrarySystem.Models
{
    // The root object saved to / loaded from library.json
    public class LibraryData
    {
        public List<Book> Books { get; set; } = new();
        public List<Member> Members { get; set; } = new();
        public List<Loan> Loans { get; set; } = new();
    }
}
