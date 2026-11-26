using System;
using System.Drawing;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Ventana principal: las pestañas visibles dependen del rol (RB-002).</summary>
    public class FrmPrincipal : Form
    {
        private TabControl tabs;
        private ToolStripStatusLabel lblSesion, lblHora;
        private Timer _reloj;
        public bool CerrarSesion { get; private set; }

        public FrmPrincipal()
        {
            Text = "SIGEPOSTA - " + Sesion.Posta.Nombre;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1180, 760);
            MinimumSize = new Size(1050, 640);

            // Menú
            MenuStrip menu = new MenuStrip();
            ToolStripMenuItem mArchivo = new ToolStripMenuItem("Archivo");
            mArchivo.DropDownItems.Add("Cambiar mi contraseña...", null, CambiarClave);
            mArchivo.DropDownItems.Add("Cerrar sesión", null, delegate { CerrarSesion = true; Close(); });
            mArchivo.DropDownItems.Add(new ToolStripSeparator());
            mArchivo.DropDownItems.Add("Salir", null, delegate { Close(); });
            ToolStripMenuItem mAyuda = new ToolStripMenuItem("Ayuda");
            mAyuda.DropDownItems.Add("Acerca de SIGEPOSTA", null, delegate
            {
                UI.Info("SIGEPOSTA - Sistema Integral de Gestión para las Postas de Salud del Ayacucho Urbano\n\n" +
                        "Escuela de Educación Superior Tecnológica La Pontificia\nIngeniería de Sistemas de Información\nCurso: Programación Orientada a Objetos (EIS24-014)\n\n" +
                        "Caso ficticio con fines académicos.\nHuella de la llave de cifrado: " + ServicioCifrado.Huella);
            });
            menu.Items.Add(mArchivo); menu.Items.Add(mAyuda);
            MainMenuStrip = menu;

            StatusStrip estado = new StatusStrip();
            lblSesion = new ToolStripStatusLabel(Sesion.Usuario.NombreCompleto + "  |  Rol: " + Sesion.Rol + "  |  Posta: " + Sesion.Posta.Nombre);
            lblSesion.Spring = true; lblSesion.TextAlign = ContentAlignment.MiddleLeft;
            lblHora = new ToolStripStatusLabel(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
            estado.Items.Add(lblSesion); estado.Items.Add(lblHora);
            _reloj = new Timer(); _reloj.Interval = 1000;
            _reloj.Tick += delegate { lblHora.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"); };
            _reloj.Start();

            // Banner con la posta de trabajo (siempre visible)
            Panel banner = new Panel();
            banner.Dock = DockStyle.Top; banner.Height = 56; banner.BackColor = UI.Azul;
            Label bNombre = new Label();
            bNombre.Text = Sesion.Posta.Nombre.ToUpperInvariant();
            bNombre.ForeColor = Color.White; bNombre.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            bNombre.Left = 14; bNombre.Top = 4; bNombre.Width = 1000; bNombre.Height = 28;
            Label bDetalle = new Label();
            bDetalle.Text = "Categoría " + Sesion.Posta.Categoria + "   |   Distrito: " + Sesion.Posta.Distrito + "   |   Responsable: " + Sesion.Posta.Responsable +
                            "   |   Red de Salud Ayacucho";
            bDetalle.ForeColor = Color.FromArgb(255, 217, 102); bDetalle.Font = new Font("Segoe UI", 9F);
            bDetalle.Left = 16; bDetalle.Top = 32; bDetalle.Width = 1000; bDetalle.Height = 18;
            banner.Controls.Add(bNombre); banner.Controls.Add(bDetalle);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            tabs.Font = new Font("Segoe UI", 9.5F);
            RolUsuario rol = Sesion.Rol;
            if (Permisos.GestionaPacientes(rol)) Agregar("Pacientes", new UcPacientes());
            if (Permisos.ProgramaCitas(rol) || rol == RolUsuario.Medico) Agregar("Citas", new UcCitas());
            Agregar("Cola de atención", new UcCola());
            if (Permisos.VeInventario(rol)) Agregar("Inventario", new UcInventario());
            if (Permisos.VeReportes(rol)) Agregar("Reportes", new UcReportes());
            if (Permisos.GestionaPostas(rol)) Agregar("Postas", new UcPostas());
            if (Permisos.GestionaPersonal(rol)) Agregar("Personal", new UcPersonal());
            if (Permisos.GestionaRespaldo(rol)) Agregar("Respaldo y seguridad", new UcRespaldo());

            Controls.Add(tabs);
            Controls.Add(banner);
            Controls.Add(estado);
            Controls.Add(menu);
            tabs.BringToFront();

            tabs.SelectedIndexChanged += delegate { Cargar(); };
            Shown += delegate { Cargar(); };
            FormClosed += delegate { _reloj.Stop(); Auditoria.Registrar("LOGOUT", ""); };
        }

        private void Agregar(string titulo, UserControl uc)
        {
            TabPage pag = new TabPage(titulo);
            pag.Controls.Add(uc);
            tabs.TabPages.Add(pag);
        }

        private void Cargar()
        {
            if (tabs.SelectedTab == null || tabs.SelectedTab.Controls.Count == 0) return;
            IRecargable r = tabs.SelectedTab.Controls[0] as IRecargable;
            if (r == null) return;
            try
            {
                Cursor = Cursors.WaitCursor;
                r.Recargar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            finally { Cursor = Cursors.Default; }
        }

        private void CambiarClave(object s, EventArgs e)
        {
            string[] r = UI.Pedir("Cambiar contraseña", new Campo("Contraseña actual", true), new Campo("Nueva contraseña (mín. 6)", true), new Campo("Repita la nueva", true));
            if (r == null) return;
            try
            {
                if (!RepoUsuarios.VerificarClave(Sesion.Usuario.IdUsuario, r[0])) { UI.Error("La contraseña actual es incorrecta."); return; }
                if (r[1] != r[2]) { UI.Error("Las contraseñas nuevas no coinciden."); return; }
                RepoUsuarios.CambiarClave(Sesion.Usuario.IdUsuario, r[1]);
                Auditoria.Registrar("CAMBIO_CLAVE", "");
                UI.Info("Contraseña actualizada.");
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
