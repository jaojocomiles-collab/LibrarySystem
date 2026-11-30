using LibrarySystem.Business;
using LibrarySystem.Data;

namespace LibrarySystem
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Wire the layers together: UI -> Business -> Data
            string path = Path.Combine(AppContext.BaseDirectory, "Data", "library.json");

            try
            {
                var repository = new JsonLibraryRepository(path);
                var service = new LibraryService(repository);
                Application.Run(new LibForm(service));
            }
            catch (Exception ex)
            {
                MessageBox.Show("The library file could not be loaded.\n" + ex.Message,
                    "Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
