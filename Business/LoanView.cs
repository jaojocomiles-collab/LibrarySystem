namespace LibrarySystem.Business
{
    // simple display-friendly version of the overdue tab.
    public record LoanView(
        int Id,
        string Book, // shows the book title
        string Member, // shows whos member who borrow
        string Borrowed, // shows what date the book was barrowed
        string Due, // shows when is the due date
        string Returned, // shows what date the member return the book
        string Status, // shows if the book is barrowed, returned or over due
        int DaysLate, // how many days the books overdue
        string Fine); // how much is the fine
}

// huhuhu with explanation po para hindi ako malito/ ma mental block
