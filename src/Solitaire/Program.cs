using System.Windows.Forms;

namespace Solitaire;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new TitleForm());
    }
}
