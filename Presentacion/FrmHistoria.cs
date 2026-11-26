using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Respaldo;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Historia clínica electrónica única. Descifra diagnósticos solo para personal autorizado (RB-002) y deja registro de auditoría.</summary>
    public class FrmHistoria : Form
    {
        private readonly Paciente _paciente;
        private HistoriaClinica _historia;

        public FrmHistoria(Paciente p)
        {
            _paciente = p;
            Text = "Historia clínica " + p.NumeroHistoriaClinica + " - " + p.NombreCompleto;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1000, 560);

            TableLayoutPanel t = UI.Filas(70, -100, 46);
            Controls.Add(t);
            Label cab = new Label();
            cab.Text = p.MostrarDatos().Replace("****" + p.Dni.Substring(4), p.Dni) + "\nPosta asignada: " + p.PostaAsignada +
                       "    |    Dirección: " + p.Direccion + "    |    Teléfono: " + p.Telefono;
            cab.Font = new Font("Segoe UI", 10F, FontStyle.Bold); cab.ForeColor = UI.Azul; cab.Padding = new Padding(8, 8, 0, 0);
            UI.Fila(t, 0, cab);

            DataGridView g = UI.Grid();
            UI.Fila(t, 1, g);

            Panel pie = UI.Panel();
            pie.Controls.Add(UI.Btn("Exportar respaldo cifrado (.sigebak)...", 10, 8, 260, Exportar));
            pie.Controls.Add(UI.Btn("Cerrar", 280, 8, 90, delegate { Close(); }));
            UI.Fila(t, 2, pie);

            try
            {
                _historia = RepoAtenciones.ObtenerHistoria(p);
                Auditoria.Registrar("VER_HISTORIA", p.NumeroHistoriaClinica);
                g.DataSource = _historia.ListaAtenciones.Select(a =>
                {
                    string[] d = ServicioCifrado.DescifrarBase64(a.DiagnosticoCifrado).Split(new char[] { '|' }, 2);
                    return new
                    {
                        Ingreso = a.FechaIngreso.ToString("dd/MM/yyyy HH:mm"),
                        Egreso = a.FechaEgreso.ToString("HH:mm"),
                        CIE10 = d[0],
                        Diagnostico = d.Length > 1 ? d[1] : "",
                        Tratamiento = ServicioCifrado.DescifrarBase64(a.TratamientoCifrado),
                        FUA = a.NumeroFUA,
                        Emergencia = a.EsEmergencia ? "Sí" : "",
                        Derivacion = a.Derivado ? a.DestinoDerivacion : "",
                        AtendidoPor = a.NombrePersonal
                    };
                }).ToList();
                UI.Cabeceras(g, "Diagnostico=Diagnóstico", "Derivacion=Derivación", "AtendidoPor=Atendido por");
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Exportar(object s, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Respaldo SIGEPOSTA (*.sigebak)|*.sigebak";
                sfd.FileName = "historia_" + _paciente.NumeroHistoriaClinica + ".sigebak";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    long bytes = ServicioRespaldo.ExportarHistoria(_historia, sfd.FileName, Sesion.Usuario.NombreUsuario);
                    Auditoria.Registrar("EXPORTAR_HISTORIA", _paciente.NumeroHistoriaClinica);
                    UI.Info("Respaldo generado (XML → GZip → AES): " + bytes + " bytes.\n" + sfd.FileName);
                }
                catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            }
        }
    }
}
