using LibrarySystem.Models;

namespace LibrarySystem.Data
{
    // DATA LOGIC contract: how records are read, inserted, deleted and saved.
    // No business rules here (no "max 3 books", no fines, no validation).
    public interface ILibraryRepository
    {
        // Books
        IReadOnlyList<Book> GetAllBooks();
        Book? GetBookById(int id);
        void InsertBook(Book book);          // assigns the new Id
        void DeleteBook(Book book);

        // Members
        IReadOnlyList<Member> GetAllMembers();
        Member? GetMemberById(int id);
        void InsertMember(Member member);    // assigns the new Id
        void DeleteMember(Member member);

        // Loans
        IReadOnlyList<Loan> GetAllLoans();
        Loan? GetLoanById(int id);
        void InsertLoan(Loan loan);          // assigns the new Id

        // Persist changes made to records that were already loaded (edits)
        void SaveChanges();
    }
}
