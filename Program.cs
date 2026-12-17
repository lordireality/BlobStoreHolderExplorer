using System;
using System.Windows.Forms;

namespace BlobStoreHolderExplorer
{
    /// <summary>Точка входа в приложение BlobStoreHolderExplorer.</summary>
    internal static class Program
    {
        /// <summary>Запускает главную форму в потоке STA для работы с диалогами Windows и буфером обмена.</summary>
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
