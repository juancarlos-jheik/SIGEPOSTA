using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Inventario de medicamentos por posta: ingresos, salidas, stock mínimo y alertas de vencimiento.</summary>
    public class UcInventario : UserControl, IRecargable
    {
        private const int DiasAlertaVencimiento = 30;
        private TextBox txtNombre, txtPresentacion;
        private NumericUpDown numStock, numMinimo;
        private DateTimePicker dtpVence;
        private ComboBox cmbPosta;
        private Label lblAlertas;
        private CheckBox chkSoloAlertas;
        private DataGridView grid, gridMov;
        private Button btnGuardar, btnIngreso, btnSalida;
        private List<Medicamento> _lista = new List<Medicamento>();
        private Medicamento _sel;
        private bool _cargando;

        public UcInventario()
        {
            Dock = DockStyle.Fill;
            bool edita = Permisos.EditaInventario(Sesion.Rol);
            TableLayoutPanel t = UI.Filas(125, 28, -55, 22, -45);
            Controls.Add(t);

            Panel p = UI.Panel();
            txtNombre = UI.ConEtiqueta(p, "Medicamento", new TextBox(), 10, 6, 240);
            txtPresentacion = UI.ConEtiqueta(p, "Presentación", new TextBox(), 260, 6, 170);
            numStock = UI.ConEtiqueta(p, "Stock inicial", new NumericUpDown(), 440, 6, 90);
            numStock.Maximum = 100000;
            numMinimo = UI.ConEtiqueta(p, "Stock mínimo", new NumericUpDown(), 540, 6, 90);
            numMinimo.Maximum = 100000; numMinimo.Value = 10;
            dtpVence = UI.ConEtiqueta(p, "Vencimiento", UI.Fecha(), 640, 6, 120);
            dtpVence.Value = DateTime.Today.AddYears(1);
            cmbPosta = UI.ConEtiqueta(p, "Posta", UI.Cmb(), 770, 6, 250);
            cmbPosta.SelectionChangeCommitted += delegate { Recargar(); };

            p.Controls.Add(UI.Btn("Nuevo", 10, 82, 80, delegate { Limpiar(); }));
            btnGuardar = UI.Btn("Guardar", 100, 82, 90, Guardar);
            btnIngreso = UI.Btn("Registrar ingreso", 200, 82, 130, delegate { Movimiento(TipoMovimiento.Ingreso); });
            btnSalida = UI.Btn("Registrar salida", 340, 82, 130, delegate { Movimiento(TipoMovimiento.Salida); });
            p.Controls.Add(btnGuardar); p.Controls.Add(btnIngreso); p.Controls.Add(btnSalida);
            btnGuardar.Enabled = edita; btnIngreso.Enabled = edita; btnSalida.Enabled = edita;
            UI.Fila(t, 0, p);

            Panel a = UI.Panel();
            lblAlertas = UI.Lbl("", 10, 6, 700); lblAlertas.ForeColor = Color.Firebrick; lblAlertas.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            a.Controls.Add(lblAlertas);
            chkSoloAlertas = new CheckBox(); chkSoloAlertas.Text = "Mostrar solo alertas"; chkSoloAlertas.Left = 760; chkSoloAlertas.Top = 3; chkSoloAlertas.Width = 160;
            chkSoloAlertas.CheckedChanged += delegate { Pintar(); };
            a.Controls.Add(chkSoloAlertas);
            UI.Fila(t, 1, a);

            grid = UI.Grid();
            grid.SelectionChanged += delegate { Seleccionar(); };
            UI.Fila(t, 2, grid);
            Label lm = UI.Lbl("Últimos movimientos de inventario", 8, 4, 400); lm.ForeColor = UI.Azul;
            UI.Fila(t, 3, lm);
            gridMov = UI.Grid();
            UI.Fila(t, 4, gridMov);
        }

        private Posta PostaActual() { return cmbPosta.SelectedItem as Posta; }

        public void Recargar()
        {
            if (_cargando) return;
            try
            {
                if (cmbPosta.DataSource == null)
                {
                    _cargando = true;
                    cmbPosta.DataSource = RepoPostas.Listar(true); cmbPosta.DisplayMember = "Nombre";
                    foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == Sesion.Posta.IdPosta) cmbPosta.SelectedItem = o;
                    cmbPosta.Enabled = Sesion.Rol == RolUsuario.Administrador;
                    _cargando = false;
                }
                Posta po = PostaActual();
                Contexto.Memoria.InventarioPorPosta = RepoInventario.CargarPorPosta();   // Dictionary<posta, List<Medicamento>>
                List<Medicamento> l;
                _lista = Contexto.Memoria.InventarioPorPosta.TryGetValue(po.IdPosta, out l) ? l : new List<Medicamento>();
                Pintar();
                gridMov.DataSource = RepoInventario.Movimientos(po.IdPosta);
                UI.Ocultar(gridMov, "Id");
            }
            catch (Exception ex) { _cargando = false; UI.Error(UI.MensajeError(ex)); }
        }

        private void Pintar()
        {
            Posta po = PostaActual();
            if (po == null) return;
            IEnumerable<Medicamento> q = _lista;
            if (chkSoloAlertas.Checked) q = Contexto.Memoria.MedicamentosEnAlerta(po.IdPosta, DiasAlertaVencimiento);   // LINQ
            grid.DataSource = q.OrderBy(m => m.Nombre).Select(m => new
            {
                Id = m.IdMedicamento, Medicamento = m.Nombre, Presentacion = m.Presentacion, Stock = m.StockActual, Minimo = m.StockMinimo,
                Vence = m.FechaVencimiento.ToString("dd/MM/yyyy"), Dias = m.DiasParaVencer, Alerta = m.Alerta(DiasAlertaVencimiento)
            }).ToList();
            UI.Ocultar(grid, "Id");
            UI.Cabeceras(grid, "Presentacion=Presentación", "Minimo=Mínimo", "Dias=Días p/ vencer");
            foreach (DataGridViewRow r in grid.Rows)
            {
                string al = Convert.ToString(r.Cells["Alerta"].Value);
                if (al == "VENCIDO" || al == "AGOTADO") r.DefaultCellStyle.BackColor = Color.MistyRose;
                else if (al == "STOCK BAJO") r.DefaultCellStyle.BackColor = Color.LemonChiffon;
                else if (al == "POR VENCER") r.DefaultCellStyle.BackColor = Color.PeachPuff;
            }
            int bajos = Contexto.Memoria.MedicamentosStockMenorAlMinimo(po.IdPosta).Count();
            int vencidos = _lista.Count(m => m.EstaVencido);
            int porVencer = _lista.Count(m => m.PorVencer(DiasAlertaVencimiento));
            lblAlertas.Text = "ALERTAS → stock bajo/agotado: " + bajos + "   |   por vencer (≤" + DiasAlertaVencimiento + " días): " + porVencer + "   |   vencidos: " + vencidos;
        }

        private void Seleccionar()
        {
            int id = UI.IdSeleccionado(grid);
            _sel = _lista.FirstOrDefault(m => m.IdMedicamento == id);
            if (_sel == null) return;
            txtNombre.Text = _sel.Nombre; txtPresentacion.Text = _sel.Presentacion;
            numStock.Value = _sel.StockActual; numStock.Enabled = false;     // el stock solo cambia con movimientos
            numMinimo.Value = _sel.StockMinimo; dtpVence.Value = _sel.FechaVencimiento < dtpVence.MinDate ? dtpVence.MinDate : _sel.FechaVencimiento;
        }

        private void Limpiar()
        {
            _sel = null; grid.ClearSelection();
            txtNombre.Clear(); txtPresentacion.Clear(); numStock.Enabled = true; numStock.Value = 0; numMinimo.Value = 10;
            dtpVence.Value = DateTime.Today.AddYears(1); txtNombre.Focus();
        }

        private void Guardar(object s, EventArgs e)
        {
            try
            {
                Medicamento m = _sel ?? new Medicamento();
                m.IdPosta = PostaActual().IdPosta; m.Nombre = txtNombre.Text; m.Presentacion = txtPresentacion.Text.Trim();
                m.StockMinimo = (int)numMinimo.Value; m.FechaVencimiento = dtpVence.Value.Date;
                if (_sel == null) { m.StockActual = (int)numStock.Value; RepoInventario.Insertar(m, Sesion.Usuario.IdUsuario); }
                else RepoInventario.Actualizar(m);
                UI.Info("Medicamento guardado.");
                Limpiar(); Recargar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Movimiento(TipoMovimiento tipo)
        {
            if (_sel == null) { UI.Aviso("Seleccione un medicamento de la lista."); return; }
            string[] r = UI.Pedir((tipo == TipoMovimiento.Ingreso ? "Ingreso de " : "Salida de ") + _sel.Nombre,
                new Campo("Cantidad"), new Campo(tipo == TipoMovimiento.Ingreso ? "Motivo (compra, donación, transferencia...)" : "Motivo (merma, vencimiento, transferencia...)"));
            if (r == null) return;
            int cant;
            if (!int.TryParse(r[0], out cant) || cant <= 0) { UI.Aviso("Ingrese una cantidad entera mayor que cero."); return; }
            try
            {
                RepoInventario.RegistrarMovimiento(_sel.IdMedicamento, tipo, cant, r[1].Trim(), Sesion.Usuario.IdUsuario);
                Recargar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
