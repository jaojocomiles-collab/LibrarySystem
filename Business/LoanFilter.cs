namespace LibrarySystem.Business
{
    public enum LoanFilter
    {
        Overdue,   // not returned and past the due date (these carry a fine)
        Active,    // not returned yet
        All        // full history
    }
}
