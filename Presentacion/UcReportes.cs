using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Respaldo;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Reportes: pacientes atendidos por posta, medicamentos con stock crítico y citas del día. Exporta CSV o .xml.gz.</summary>
    public class UcReportes : UserControl, IRecargable
    {
        private DateTimePicker dtpDesde, dtpHasta;
        private ComboBox cmbPosta;
        private DataGridView grid;
        private Label lblTitulo;
        private DataTable _actual;
        private string _nombre = "reporte";

        public UcReportes()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(112, 24, -100);
            Controls.Add(t);
            Panel p = UI.Panel();
            dtpDesde = UI.ConEtiqueta(p, "Desde", UI.Fecha(), 10, 6, 120); dtpDesde.Value = DateTime.Today.AddDays(-30);
            dtpHasta = UI.ConEtiqueta(p, "Hasta", UI.Fecha(), 140, 6, 120); dtpHasta.Value = DateTime.Today;
            cmbPosta = UI.ConEtiqueta(p, "Posta (stock y citas)", UI.Cmb(), 270, 6, 300);

            bool clin = Permisos.VeReportesClinicos(Sesion.Rol);
            Button b1 = UI.Btn("Pacientes atendidos por posta", 10, 70, 210, delegate { Generar("atendidos"); });
            Button b2 = UI.Btn("Medicamentos con stock crítico", 230, 70, 210, delegate { Generar("stock"); });
            Button b3 = UI.Btn("Citas del día (fecha 'Hasta')", 450, 70, 210, delegate { Generar("citas"); });
            b1.Enabled = clin; b2.Enabled = clin;
            p.Controls.Add(b1); p.Controls.Add(b2); p.Controls.Add(b3);
            p.Controls.Add(UI.Btn("Exportar CSV", 700, 70, 110, ExportarCsv));
            p.Controls.Add(UI.Btn("Exportar .xml.gz", 820, 70, 130, ExportarGz));
            UI.Fila(t, 0, p);

            lblTitulo = UI.Lbl("Seleccione un reporte", 8, 4, 800); lblTitulo.ForeColor = UI.Azul;
            UI.Fila(t, 1, lblTitulo);
            grid = UI.Grid();
            UI.Fila(t, 2, grid);
        }

        public void Recargar()
        {
            if (cmbPosta.DataSource != null) return;
            List<Posta> postas = RepoPostas.Listar(true);
            cmbPosta.DataSource = postas; cmbPosta.DisplayMember = "Nombre";
            foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == Sesion.Posta.IdPosta) cmbPosta.SelectedItem = o;
            cmbPosta.Enabled = Sesion.Rol == RolUsuario.Administrador;
        }

        private void Generar(string tipo)
        {
            try
            {
                Posta po = cmbPosta.SelectedItem as Posta;
                Cursor = Cursors.WaitCursor;
                switch (tipo)
                {
                    case "atendidos":
                        _actual = RepoReportes.PacientesAtendidosPorPosta(dtpDesde.Value, dtpHasta.Value);
                        lblTitulo.Text = "Pacientes atendidos por posta del " + dtpDesde.Value.ToString("dd/MM/yyyy") + " al " + dtpHasta.Value.ToString("dd/MM/yyyy");
                        _nombre = "atendidos_por_posta"; break;
                    case "stock":
                        _actual = RepoReportes.StockCritico(po.IdPosta, 30);
                        lblTitulo.Text = "Medicamentos con stock crítico o por vencer (30 días) - " + po.Nombre;
                        _nombre = "stock_critico"; break;
                    default:
                        _actual = RepoReportes.CitasDelDia(po.IdPosta, dtpHasta.Value);
                        lblTitulo.Text = "Citas del " + dtpHasta.Value.ToString("dd/MM/yyyy") + " - " + po.Nombre;
                        _nombre = "citas_del_dia"; break;
                }
                grid.DataSource = _actual;
                UI.Ocultar(grid, "Id");
                Auditoria.Registrar("REPORTE", _nombre);
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            finally { Cursor = Cursors.Default; }
        }

        private static string Csv(string v)
        {
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        }

        private void ExportarCsv(object s, EventArgs e)
        {
            if (_actual == null) { UI.Aviso("Genere primero un reporte."); return; }
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "CSV (*.csv)|*.csv"; sfd.FileName = _nombre + "_" + DateTime.Today.ToString("yyyyMMdd") + ".csv";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    StringBuilder sb = new StringBuilder();
                    List<string> cab = new List<string>();
                    foreach (DataColumn c in _actual.Columns) cab.Add(Csv(c.ColumnName));
                    sb.AppendLine(string.Join(";", cab.ToArray()));
                    foreach (DataRow r in _actual.Rows)
                    {
                        List<string> f = new List<string>();
                        foreach (object v in r.ItemArray) f.Add(Csv(Convert.ToString(v)));
                        sb.AppendLine(string.Join(";", f.ToArray()));
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));   // UTF-8 con BOM: Excel respeta las tildes
                    UI.Info("Reporte exportado.");
                }
                catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            }
        }

        private void ExportarGz(object s, EventArgs e)
        {
            if (_actual == null) { UI.Aviso("Genere primero un reporte."); return; }
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "XML comprimido (*.xml.gz)|*.gz"; sfd.FileName = _nombre + "_" + DateTime.Today.ToString("yyyyMMdd") + ".xml.gz";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    long bytes = ServicioRespaldo.ExportarTablaComprimida(_actual, sfd.FileName);
                    UI.Info("Reporte comprimido con GZip: " + bytes + " bytes.");
                }
                catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            }
        }
    }
}
