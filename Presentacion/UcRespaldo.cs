using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Respaldo;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>
    /// Respaldo y seguridad (Unidades 3, 4 y 5): respaldo masivo cifrado y comprimido ejecutado en un Thread aparte,
    /// verificación de respaldos, gestión de la llave de cifrado, evidencia de datos cifrados y auditoría de accesos.
    /// </summary>
    public class UcRespaldo : UserControl, IRecargable
    {
        private ComboBox cmbPosta;
        private ProgressBar barra;
        private Label lblEstado, lblLlave;
        private TextBox txtLog;
        private Button btnRespaldar;

        public UcRespaldo()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(200, -100);
            Controls.Add(t);
            Panel p = UI.Panel();

            Label g1 = UI.Lbl("1. Respaldo de historias clínicas de una posta (XML → GZip → AES)", 10, 8, 600);
            g1.Font = new Font("Segoe UI", 9F, FontStyle.Bold); g1.ForeColor = UI.Azul;
            p.Controls.Add(g1);
            cmbPosta = UI.ConEtiqueta(p, "Posta", UI.Cmb(), 10, 30, 330);
            btnRespaldar = UI.Btn("Generar respaldo...", 350, 48, 150, Respaldar);
            p.Controls.Add(btnRespaldar);
            p.Controls.Add(UI.Btn("Abrir / verificar respaldo...", 510, 48, 190, Verificar));
            barra = new ProgressBar(); barra.Left = 10; barra.Top = 86; barra.Width = 690; barra.Height = 18;
            p.Controls.Add(barra);
            lblEstado = UI.Lbl("", 10, 108, 690); lblEstado.ForeColor = Color.DimGray;
            p.Controls.Add(lblEstado);

            Label g2 = UI.Lbl("2. Llave de cifrado y evidencias", 10, 136, 400);
            g2.Font = new Font("Segoe UI", 9F, FontStyle.Bold); g2.ForeColor = UI.Azul;
            p.Controls.Add(g2);
            lblLlave = UI.Lbl("", 10, 158, 690); lblLlave.ForeColor = Color.DimGray;
            p.Controls.Add(lblLlave);
            p.Controls.Add(UI.Btn("Exportar llave...", 10, 160 + 22, 130, ExportarLlave));
            p.Controls.Add(UI.Btn("Importar llave...", 150, 160 + 22, 130, ImportarLlave));
            Button ev = UI.Btn("Ver DNI cifrado en la BD", 290, 160 + 22, 190, Evidencia);
            p.Controls.Add(ev);
            p.Controls.Add(UI.Btn("Ver auditoría de accesos", 490, 160 + 22, 190, delegate
            {
                try { UI.MostrarTabla("Auditoría de accesos (RB-002)", Auditoria.Listar()); } catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            }));
            UI.Fila(t, 0, p);

            txtLog = new TextBox();
            txtLog.Multiline = true; txtLog.ReadOnly = true; txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Font = new Font("Consolas", 9F); txtLog.BackColor = Color.White;
            UI.Fila(t, 1, txtLog);
        }

        public void Recargar()
        {
            if (cmbPosta.DataSource == null)
            {
                cmbPosta.DataSource = RepoPostas.Listar(false); cmbPosta.DisplayMember = "Nombre";
                foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == Sesion.Posta.IdPosta) cmbPosta.SelectedItem = o;
            }
            lblLlave.Text = "Huella de la llave de esta PC: " + ServicioCifrado.Huella + "   |   Guardada en: " + AlmacenAislado.Descripcion;
        }

        private void Log(string s) { txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine); }

        /// <summary>El respaldo se arma en un Thread secundario; la interfaz se actualiza con BeginInvoke.</summary>
        private void Respaldar(object s, EventArgs e)
        {
            Posta posta = cmbPosta.SelectedItem as Posta;
            if (posta == null) return;
            string ruta;
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Respaldo SIGEPOSTA (*.sigebak)|*.sigebak";
                sfd.FileName = "respaldo_" + posta.Nombre.Replace(' ', '_').Replace('.', '_') + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".sigebak";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                ruta = sfd.FileName;
            }
            btnRespaldar.Enabled = false; barra.Value = 0;
            string usuario = Sesion.Usuario.NombreUsuario;
            Thread hilo = new Thread(delegate()
            {
                try
                {
                    List<HistoriaClinica> historias = RepoAtenciones.HistoriasDePosta(posta.IdPosta, delegate(int i, int total)
                    {
                        BeginInvoke((Action)delegate { barra.Value = total == 0 ? 0 : i * 80 / total; lblEstado.Text = "Leyendo historia " + i + " de " + total + "..."; });
                    });
                    BeginInvoke((Action)delegate { lblEstado.Text = "Serializando (XML), comprimiendo (GZip) y cifrando (AES)..."; barra.Value = 90; });
                    RespaldoPosta r = new RespaldoPosta();
                    r.Posta = posta.Nombre; r.FechaGeneracion = DateTime.Now; r.GeneradoPor = usuario; r.Historias = historias;
                    long bytes = ServicioRespaldo.Guardar(r, ruta);
                    int atenciones = 0;
                    foreach (HistoriaClinica h in historias) atenciones += h.ListaAtenciones.Count;
                    BeginInvoke((Action)delegate
                    {
                        barra.Value = 100; btnRespaldar.Enabled = true; lblEstado.Text = "Respaldo completado.";
                        Log("RESPALDO " + posta.Nombre + ": " + historias.Count + " historias, " + atenciones + " atenciones, " + bytes + " bytes → " + ruta);
                        Auditoria.Registrar("RESPALDO", posta.Nombre);
                    });
                }
                catch (Exception ex)
                {
                    BeginInvoke((Action)delegate { btnRespaldar.Enabled = true; lblEstado.Text = ""; UI.Error("No se pudo generar el respaldo:\n" + UI.MensajeError(ex)); });
                }
            });
            hilo.IsBackground = true;
            hilo.Start();
        }

        private void Verificar(object s, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Respaldo SIGEPOSTA (*.sigebak)|*.sigebak";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    RespaldoPosta r = ServicioRespaldo.Abrir(ofd.FileName);
                    Log("RESPALDO VÁLIDO (integridad comprobada): " + ofd.FileName);
                    Log("  Posta: " + r.Posta + " | generado: " + r.FechaGeneracion.ToString("dd/MM/yyyy HH:mm") + " por " + r.GeneradoPor + " | historias: " + r.Historias.Count);
                    foreach (HistoriaClinica h in r.Historias)
                        Log("  " + h.NumeroHistoria + "  " + h.Paciente.NombreCompleto + "  (" + h.ListaAtenciones.Count + " atenciones; diagnósticos permanecen cifrados)");
                }
                catch (Exception ex) { UI.Error("El respaldo no es válido o fue alterado:\n" + ex.Message); }
            }
        }

        private void ExportarLlave(object s, EventArgs e)
        {
            string[] r = UI.Pedir("Exportar llave de cifrado", new Campo("Frase de protección (mín. 8 caracteres)", true), new Campo("Repita la frase", true));
            if (r == null) return;
            if (r[0] != r[1]) { UI.Aviso("Las frases no coinciden."); return; }
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Llave SIGEPOSTA (*.sigekey)|*.sigekey"; sfd.FileName = "llave_sigeposta.sigekey";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ServicioCifrado.ExportarLlave(sfd.FileName, r[0]);
                    Auditoria.Registrar("EXPORTAR_LLAVE", ServicioCifrado.Huella);
                    Log("Llave exportada (protegida con frase). Guárdela en un lugar seguro: " + sfd.FileName);
                }
                catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            }
        }

        private void ImportarLlave(object s, EventArgs e)
        {
            if (!UI.Confirmar("Importar una llave reemplaza la llave de esta PC. ¿Continuar?")) return;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Llave SIGEPOSTA (*.sigekey)|*.sigekey";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                string[] r = UI.Pedir("Importar llave de cifrado", new Campo("Frase de protección", true));
                if (r == null) return;
                try
                {
                    ServicioCifrado.ImportarLlave(ofd.FileName, r[0]);
                    Auditoria.Registrar("IMPORTAR_LLAVE", ServicioCifrado.Huella);
                    Log("Llave importada. Nueva huella: " + ServicioCifrado.Huella);
                    Recargar();
                    UI.Info("Llave importada. Cierre sesión y vuelva a ingresar para recargar los datos.");
                }
                catch (Exception ex) { UI.Error(ex.Message); }
            }
        }

        /// <summary>Evidencia de la Unidad 4: muestra cómo quedan guardados los datos sensibles en la BD.</summary>
        private void Evidencia(object s, EventArgs e)
        {
            try
            {
                DataTable dt = Db.Tabla("SELECT TOP 5 IdPersona, Nombres, Apellidos, DniCifrado, DniHash FROM Persona ORDER BY IdPersona");
                Log("EVIDENCIA DE CIFRADO — así se guarda el DNI en la tabla Persona (VARBINARY, AES-256 + HMAC):");
                foreach (DataRow r in dt.Rows)
                {
                    byte[] c = (byte[])r["DniCifrado"];
                    string hex = BitConverter.ToString(c, 0, Math.Min(c.Length, 24)).Replace("-", "");
                    Log("  " + r["Apellidos"] + ", " + r["Nombres"] + "  →  DniCifrado = 0x" + hex + "...   DniHash = " + ((string)r["DniHash"]).Substring(0, 16) + "...");
                }
                Log("  (el DNI y el diagnóstico solo se descifran en pantalla para el personal autorizado)");
                Auditoria.Registrar("EVIDENCIA_CIFRADO", "consulta");
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
