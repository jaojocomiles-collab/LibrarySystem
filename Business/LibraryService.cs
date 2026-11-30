using LibrarySystem.Data;
using LibrarySystem.Models;

namespace LibrarySystem.Business
{
    // BUSINESS LOGIC:: validation, borrowing rules, fines, statistics.
    public class LibraryService
    {
        // books overdue rules
        public const int LoanDays = 7; // the fine count starts after this 7 days starting the overdue date
        public const decimal FinePerDay = 5m;          // 5 pesos per overdue day
        public const int MaxActiveLoansPerMember = 3;

        private readonly ILibraryRepository _repo;

        public LibraryService(ILibraryRepository repo)
        {
            _repo = repo;
        }

        // ---------- Queries ----------
        public IReadOnlyList<Book> GetBooks(string search = "")
        {
            string k = search.Trim().ToLower();
            return _repo.GetAllBooks()
                .Where(b => k == "" ||
                            b.Title.ToLower().Contains(k) ||
                            b.Author.ToLower().Contains(k) ||
                            b.Id.ToString().Contains(k) ||
                            b.Category.ToLower().Contains(k))
                .OrderBy(b => b.Title)
                .ToList();
        }

        public IReadOnlyList<Book> GetAvailableBooks() =>
            _repo.GetAllBooks().Where(b => b.AvailableCopies > 0).OrderBy(b => b.Title).ToList();

        public IReadOnlyList<Member> GetMembers() =>
            _repo.GetAllMembers().OrderBy(m => m.FullName).ToList();

        public IReadOnlyList<LoanView> GetLoans(LoanFilter filter)
        {
            DateTime today = DateTime.Today;
            var books = _repo.GetAllBooks();
            var members = _repo.GetAllMembers();

            var query = _repo.GetAllLoans().Where(l => filter switch
            {
                LoanFilter.Overdue => l.ReturnedOn == null && l.DueOn < today,
                LoanFilter.Active => l.ReturnedOn == null,
                _ => true
            });

            // Overdue view: longest overdue first. Other views: newest first.
            var ordered = filter == LoanFilter.Overdue
                ? query.OrderBy(l => l.DueOn)
                : query.OrderByDescending(l => l.BorrowedOn);

            return ordered
                .Select(l =>
                {
                    DateTime endDate = l.ReturnedOn ?? today;
                    int daysLate = Math.Max(0, (endDate.Date - l.DueOn.Date).Days);
                    decimal fine = l.ReturnedOn == null ? CalculateFine(l.DueOn, today) : l.FinePaid;
                    string status = l.ReturnedOn != null ? "Returned"
                                  : l.DueOn < today ? "OVERDUE" : "Borrowed";
                    return new LoanView(
                        l.Id,
                        books.FirstOrDefault(b => b.Id == l.BookId)?.Title ?? "(deleted book)",
                        members.FirstOrDefault(m => m.Id == l.MemberId)?.FullName ?? "(deleted member)",
                        l.BorrowedOn.ToString("yyyy-MM-dd"),
                        l.DueOn.ToString("yyyy-MM-dd"),
                        l.ReturnedOn?.ToString("yyyy-MM-dd") ?? "",
                        status,
                        daysLate,
                        fine.ToString("N2"));
                })
                .ToList();
        }

        /// <summary>Total fines owed right now by all overdue, unreturned books.</summary>
        public decimal GetOutstandingFines()
        {
            DateTime today = DateTime.Today;
            return _repo.GetAllLoans()
                .Where(l => l.ReturnedOn == null)
                .Sum(l => CalculateFine(l.DueOn, today));
        }

        public (int Titles, int Copies, int Members, int OnLoan, int Overdue) GetStats()
        {
            DateTime today = DateTime.Today;
            var books = _repo.GetAllBooks();
            var active = _repo.GetAllLoans().Where(l => l.ReturnedOn == null).ToList();
            return (books.Count,
                    books.Sum(b => b.TotalCopies),
                    _repo.GetAllMembers().Count,
                    active.Count,
                    active.Count(l => l.DueOn < today));
        }

        // ---------- Books ----------
        public void AddBook(string title, string author, string category, int copies)
        {
            title = title.Trim(); author = author.Trim(); category = category.Trim();

            if (title == "") throw new LibraryException("Title is required.");
            if (author == "") throw new LibraryException("Author is required.");
            if (copies < 1) throw new LibraryException("Copies must be at least 1.");
            if (_repo.GetAllBooks().Any(b => b.Title.Equals(title, StringComparison.OrdinalIgnoreCase)
                                          && b.Author.Equals(author, StringComparison.OrdinalIgnoreCase)))
                throw new LibraryException("That book already exists.");

            _repo.InsertBook(new Book
            {
                Title = title,
                Author = author,
                Category = category == "" ? "General" : category,
                TotalCopies = copies,
                AvailableCopies = copies
            });
        }

        public void RemoveBook(int bookId)
        {
            Book book = FindBook(bookId);
            if (_repo.GetAllLoans().Any(l => l.BookId == bookId && l.ReturnedOn == null))
                throw new LibraryException("This book still has copies on loan.");

            _repo.DeleteBook(book);
        }

        // ---------- Members ----------
        public void AddMember(string fullName, string email)
        {
            fullName = fullName.Trim(); email = email.Trim();

            if (fullName == "") throw new LibraryException("Member name is required.");
            if (!email.Contains('@') || !email.Contains('.'))
                throw new LibraryException("Enter a valid email address.");
            if (_repo.GetAllMembers().Any(m => m.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
                throw new LibraryException("A member with that email already exists.");

            _repo.InsertMember(new Member
            {
                FullName = fullName,
                Email = email,
                JoinedOn = DateTime.Today
            });
        }

        public void RemoveMember(int memberId)
        {
            Member member = FindMember(memberId);
            if (_repo.GetAllLoans().Any(l => l.MemberId == memberId && l.ReturnedOn == null))
                throw new LibraryException("This member still has unreturned books.");

            _repo.DeleteMember(member);
        }

        // ---------- Borrow / Return ----------
        public void BorrowBook(int bookId, int memberId)
        {
            Book book = FindBook(bookId);
            Member member = FindMember(memberId);

            if (book.AvailableCopies < 1)
                throw new LibraryException("No copies of this book are available.");

            var memberLoans = _repo.GetAllLoans()
                .Where(l => l.MemberId == memberId && l.ReturnedOn == null).ToList();
            if (memberLoans.Count >= MaxActiveLoansPerMember)
                throw new LibraryException($"{member.FullName} already has {MaxActiveLoansPerMember} books borrowed.");
            if (memberLoans.Any(l => l.DueOn < DateTime.Today))
                throw new LibraryException($"{member.FullName} has an overdue book and must return it first.");
            if (memberLoans.Any(l => l.BookId == bookId))
                throw new LibraryException("This member already borrowed a copy of this book.");

            book.AvailableCopies--;
            _repo.InsertLoan(new Loan   // this also saves the book change (one file)
            {
                BookId = bookId,
                MemberId = memberId,
                BorrowedOn = DateTime.Today,
                DueOn = DateTime.Today.AddDays(LoanDays)
            });
        }

        /// <summary>Returns the book and gives back the fine charged (0 if on time).</summary>
        public decimal ReturnBook(int loanId)
        {
            Loan loan = _repo.GetLoanById(loanId)
                        ?? throw new LibraryException("Loan not found.");
            if (loan.ReturnedOn != null)
                throw new LibraryException("This book was already returned.");

            loan.ReturnedOn = DateTime.Today;
            loan.FinePaid = CalculateFine(loan.DueOn, DateTime.Today);

            Book? book = _repo.GetBookById(loan.BookId);
            if (book != null) book.AvailableCopies++;

            _repo.SaveChanges();
            return loan.FinePaid;
        }

        public static decimal CalculateFine(DateTime due, DateTime asOf)
        {
            int daysLate = (asOf.Date - due.Date).Days;
            return daysLate > 0 ? daysLate * FinePerDay : 0m;
        }

        // ---------- Helpers ----------
        private Book FindBook(int id) =>
            _repo.GetBookById(id) ?? throw new LibraryException("Book not found.");

        private Member FindMember(int id) =>
            _repo.GetMemberById(id) ?? throw new LibraryException("Member not found.");
    }
}
