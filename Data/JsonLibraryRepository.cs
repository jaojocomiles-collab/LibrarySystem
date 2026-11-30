using System.Text.Json;
using LibrarySystem.Models;

namespace LibrarySystem.Data
{
    // DATA LOGIC: reads/writes library.json and generates IDs.
    public class JsonLibraryRepository : ILibraryRepository
    {
        private readonly string _filePath;
        private readonly LibraryData _data;

        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public JsonLibraryRepository(string filePath)
        {
            _filePath = filePath;
            _data = LoadFromFile();
        }

        // ---------- Books ----------
        public IReadOnlyList<Book> GetAllBooks() => _data.Books.ToList();
        public Book? GetBookById(int id) => _data.Books.FirstOrDefault(b => b.Id == id);

        public void InsertBook(Book book)
        {
            book.Id = NextId(_data.Books.Select(b => b.Id));
            _data.Books.Add(book);
            SaveToFile();
        }

        public void DeleteBook(Book book)
        {
            _data.Books.Remove(book);
            SaveToFile();
        }

        // ---------- Members ----------
        public IReadOnlyList<Member> GetAllMembers() => _data.Members.ToList();
        public Member? GetMemberById(int id) => _data.Members.FirstOrDefault(m => m.Id == id);

        public void InsertMember(Member member)
        {
            member.Id = NextId(_data.Members.Select(m => m.Id));
            _data.Members.Add(member);
            SaveToFile();
        }

        public void DeleteMember(Member member)
        {
            _data.Members.Remove(member);
            SaveToFile();
        }

        // ---------- Loans ----------
        public IReadOnlyList<Loan> GetAllLoans() => _data.Loans.ToList();
        public Loan? GetLoanById(int id) => _data.Loans.FirstOrDefault(l => l.Id == id);

        public void InsertLoan(Loan loan)
        {
            loan.Id = NextId(_data.Loans.Select(l => l.Id));
            _data.Loans.Add(loan);
            SaveToFile();
        }

        public void SaveChanges() => SaveToFile();

        // ---------- File handling ----------
        private LibraryData LoadFromFile()
        {
            // First run: no file yet, start with an empty library.
            if (!File.Exists(_filePath)) return new LibraryData();

            string json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<LibraryData>(json, Options) ?? new LibraryData();
        }

        private void SaveToFile()
        {
            string? folder = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

            // Write to a temp file first so a crash cannot corrupt the real file.
            string temp = _filePath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_data, Options));
            File.Move(temp, _filePath, overwrite: true);
        }

        // highest existing ID + 1 (or 1 if empty)
        private static int NextId(IEnumerable<int> ids) => ids.Any() ? ids.Max() + 1 : 1;
    }
}
