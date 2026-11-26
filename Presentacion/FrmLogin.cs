using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Presentacion
{
    public class FrmLogin : Form
    {
        private TextBox txtUsuario, txtClave;
        private ComboBox cmbPosta;
        private Button btnIngresar, btnConexion;
        private Label lblEstado;
        private System.Collections.Generic.List<Posta> _postas;
        private int _fallos;
        private Timer _bloqueo;

        public FrmLogin()
        {
            Text = "SIGEPOSTA - Inicio de sesión";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            ClientSize = new Size(440, 470);

            Panel cab = new Panel();
            cab.Dock = DockStyle.Top; cab.Height = 134; cab.BackColor = UI.Azul;
            Label t1 = new Label();
            t1.Text = "SIGEPOSTA"; t1.ForeColor = Color.White; t1.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            t1.Left = 20; t1.Top = 10; t1.Width = 400; t1.Height = 44;
            Label t2 = new Label();
            t2.Text = "Sistema Integral de Gestión para las Postas de Salud del Ayacucho Urbano";
            t2.ForeColor = Color.FromArgb(255, 217, 102); t2.Left = 22; t2.Top = 56; t2.Width = 400; t2.Height = 36;
            Label t3 = new Label();
            t3.Text = "Caso de estudio: PS. 24 de Junio - M.R. San Juan Bautista (Ayacucho)";
            t3.ForeColor = Color.White; t3.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            t3.Left = 22; t3.Top = 98; t3.Width = 400; t3.Height = 32;
            cab.Controls.Add(t1); cab.Controls.Add(t2); cab.Controls.Add(t3);
            Controls.Add(cab);

            txtUsuario = UI.ConEtiqueta(this, "Usuario", new TextBox(), 40, 152, 360);
            txtClave = UI.ConEtiqueta(this, "Contraseña", new TextBox(), 40, 210, 360);
            txtClave.UseSystemPasswordChar = true;
            cmbPosta = UI.ConEtiqueta(this, "Posta de trabajo (el personal ingresa a su posta asignada)", UI.Cmb(), 40, 268, 360);

            btnIngresar = UI.Btn("Ingresar", 40, 334, 170, Ingresar);
            btnIngresar.Height = 34;
            btnConexion = UI.Btn("Configurar conexión...", 230, 334, 170, delegate
            {
                using (FrmConexion f = new FrmConexion())
                    if (f.ShowDialog(this) == DialogResult.OK) IniciarBaseDatos();
            });
            btnConexion.Height = 34;
            Controls.Add(btnIngresar); Controls.Add(btnConexion);
            AcceptButton = btnIngresar;

            lblEstado = UI.Lbl("", 40, 382, 360);
            lblEstado.Height = 60; lblEstado.ForeColor = Color.DimGray;
            Controls.Add(lblEstado);

            Shown += delegate { IniciarBaseDatos(); };
        }

        private void Habilitar(bool si)
        {
            txtUsuario.Enabled = si; txtClave.Enabled = si; cmbPosta.Enabled = si; btnIngresar.Enabled = si;
        }

        /// <summary>Prepara la llave, la base de datos y los datos iniciales en segundo plano (la ventana no se congela).</summary>
        private void IniciarBaseDatos()
        {
            Habilitar(false);
            btnConexion.Enabled = false;
            lblEstado.ForeColor = Color.DimGray;
            lblEstado.Text = "Conectando con SQL Server y preparando la base de datos...\nLa primera vez puede tardar unos segundos.";
            BackgroundWorker w = new BackgroundWorker();
            w.DoWork += delegate(object s, DoWorkEventArgs e)
            {
                ServicioCifrado.Inicializar();
                Conexion.InicializarBaseDatos();
                e.Result = Semilla.Preparar();
            };
            w.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                btnConexion.Enabled = true;
                if (e.Error != null)
                {
                    lblEstado.ForeColor = Color.Firebrick;
                    lblEstado.Text = "No se pudo preparar la base de datos:\n" + UI.MensajeError(e.Error) +
                                     "\nUse \"Configurar conexión...\" para indicar su servidor SQL.";
                    return;
                }
                try
                {
                    _postas = RepoPostas.Listar(true);
                    cmbPosta.DataSource = _postas;
                    cmbPosta.DisplayMember = "Nombre";
                    Posta porDefecto = _postas.FirstOrDefault(x => x.Nombre.Contains("San Juan Bautista"));
                    if (porDefecto != null) cmbPosta.SelectedItem = porDefecto;   // posta del caso de estudio
                    Habilitar(true);
                    lblEstado.Text = "Conectado. Almacenamiento de llave: " + AlmacenAislado.Descripcion + ".\nHuella de la llave de cifrado: " + ServicioCifrado.Huella;
                    txtUsuario.Focus();
                    string aviso = e.Result as string;
                    if (!string.IsNullOrEmpty(aviso)) UI.Aviso(aviso);
                }
                catch (Exception ex) { lblEstado.ForeColor = Color.Firebrick; lblEstado.Text = UI.MensajeError(ex); }
            };
            w.RunWorkerAsync();
        }

        private void Ingresar(object sender, EventArgs e)
        {
            try
            {
                Usuario u = RepoUsuarios.Autenticar(txtUsuario.Text.Trim(), txtClave.Text);
                if (u == null)
                {
                    _fallos++;
                    Auditoria.Registrar("LOGIN_FALLIDO", "Usuario: " + txtUsuario.Text.Trim());
                    txtClave.Clear();
                    if (_fallos >= 5) { Bloquear(); return; }
                    UI.Error("Usuario o contraseña incorrectos. Intento " + _fallos + " de 5.");
                    return;
                }
                Posta posta = cmbPosta.SelectedItem as Posta;
                if (u.IdPosta.HasValue)   // el personal siempre trabaja en su posta asignada
                    posta = _postas.FirstOrDefault(p => p.IdPosta == u.IdPosta.Value);
                if (posta == null) { UI.Error("Su posta asignada está dada de baja. Comuníquese con el administrador."); return; }
                Sesion.Iniciar(u, posta);
                Auditoria.Registrar("LOGIN", "Posta: " + posta.Nombre);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Bloquear()
        {
            Habilitar(false);
            int segundos = 20;
            lblEstado.ForeColor = Color.Firebrick;
            _bloqueo = new Timer();
            _bloqueo.Interval = 1000;
            _bloqueo.Tick += delegate
            {
                segundos--;
                lblEstado.Text = "Demasiados intentos fallidos. Espere " + segundos + " s.";
                if (segundos <= 0) { _bloqueo.Stop(); _fallos = 0; Habilitar(true); lblEstado.Text = ""; }
            };
            lblEstado.Text = "Demasiados intentos fallidos. Espere " + segundos + " s.";
            _bloqueo.Start();
        }
    }
}
