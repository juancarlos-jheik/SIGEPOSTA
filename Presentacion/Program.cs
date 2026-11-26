using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try { Thread.CurrentThread.CurrentCulture = new CultureInfo("es-PE"); } catch (Exception) { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                UI.Error("Ocurrió un error inesperado:\n\n" + UI.MensajeError(e.Exception));
            };

            while (true)
            {
                using (FrmLogin login = new FrmLogin())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }
                using (FrmPrincipal principal = new FrmPrincipal())
                {
                    Application.Run(principal);
                    if (!principal.CerrarSesion) break;
                }
                Sesion.Cerrar();
            }
        }
    }
}
