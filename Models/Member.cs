namespace LibrarySystem.Models
{
    public class Member
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public DateTime JoinedOn { get; set; } = DateTime.Today;

        public override string ToString() => FullName;
    }
}
