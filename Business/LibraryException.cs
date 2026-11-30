namespace LibrarySystem.Business
{
    // pop up if the users input is invalid. The UI shows the message to the user.
    public class LibraryException : Exception
    {
        public LibraryException(string message) : base(message) { }
    }
}
