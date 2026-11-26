using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Alta, edición y baja de postas de la red urbana (solo Administrador).</summary>
    public class UcPostas : UserControl, IRecargable
    {
        private TextBox txtNombre, txtDireccion, txtDistrito, txtResponsable;
        private ComboBox cmbCategoria;
        private Button btnBaja;
        private DataGridView grid;
        private List<Posta> _lista = new List<Posta>();
        private Posta _sel;

        public UcPostas()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(150, -100);
            Controls.Add(t);
            Panel p = UI.Panel();
            txtNombre = UI.ConEtiqueta(p, "Nombre de la posta", new TextBox(), 10, 8, 330);
            txtDireccion = UI.ConEtiqueta(p, "Dirección", new TextBox(), 350, 8, 330);
            txtDistrito = UI.ConEtiqueta(p, "Distrito", new TextBox(), 690, 8, 200);
            cmbCategoria = UI.ConEtiqueta(p, "Categoría", UI.Cmb(), 10, 62, 100);
            cmbCategoria.Items.AddRange(new object[] { "I-1", "I-2", "I-3" });
            cmbCategoria.SelectedIndex = 1;
            txtResponsable = UI.ConEtiqueta(p, "Responsable", new TextBox(), 120, 62, 330);
            p.Controls.Add(UI.Btn("Nueva", 470, 78, 90, delegate { Limpiar(); }));
            p.Controls.Add(UI.Btn("Guardar", 570, 78, 90, Guardar));
            btnBaja = UI.Btn("Dar de baja", 670, 78, 110, CambiarEstado);
            p.Controls.Add(btnBaja);
            UI.Fila(t, 0, p);

            grid = UI.Grid();
            grid.SelectionChanged += delegate { SeleccionarFila(); };
            UI.Fila(t, 1, grid);
        }

        public void Recargar()
        {
            _lista = RepoPostas.Listar(false);
            grid.DataSource = _lista.Select(x => new
            {
                Id = x.IdPosta, Nombre = x.Nombre, Direccion = x.Direccion, Distrito = x.Distrito,
                Categoria = x.Categoria, Responsable = x.Responsable, Estado = x.Activo ? "Activa" : "De baja"
            }).ToList();
            UI.Ocultar(grid, "Id");
            UI.Cabeceras(grid, "Direccion=Dirección", "Categoria=Categoría");
            SeleccionarFila();
        }

        private void SeleccionarFila()
        {
            int id = UI.IdSeleccionado(grid);
            _sel = _lista.FirstOrDefault(x => x.IdPosta == id);
            if (_sel == null) { btnBaja.Enabled = false; return; }
            txtNombre.Text = _sel.Nombre; txtDireccion.Text = _sel.Direccion; txtDistrito.Text = _sel.Distrito;
            txtResponsable.Text = _sel.Responsable; cmbCategoria.SelectedItem = _sel.Categoria;
            btnBaja.Enabled = true;
            btnBaja.Text = _sel.Activo ? "Dar de baja" : "Reactivar";
        }

        private void Limpiar()
        {
            _sel = null; grid.ClearSelection();
            txtNombre.Clear(); txtDireccion.Clear(); txtDistrito.Clear(); txtResponsable.Clear();
            cmbCategoria.SelectedIndex = 1; btnBaja.Enabled = false; txtNombre.Focus();
        }

        private void Guardar(object s, EventArgs e)
        {
            try
            {
                Posta p = _sel ?? new Posta();
                p.Nombre = txtNombre.Text; p.Direccion = txtDireccion.Text; p.Distrito = txtDistrito.Text;
                p.Categoria = (string)cmbCategoria.SelectedItem; p.Responsable = txtResponsable.Text;
                if (_sel == null) RepoPostas.Insertar(p); else RepoPostas.Actualizar(p);
                UI.Info("Posta guardada correctamente.");
                Recargar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void CambiarEstado(object s, EventArgs e)
        {
            if (_sel == null) return;
            try
            {
                if (_sel.Activo)
                {
                    if (!UI.Confirmar("¿Dar de baja la posta \"" + _sel.Nombre + "\"?")) return;
                    RepoPostas.DarDeBaja(_sel.IdPosta);
                }
                else RepoPostas.Reactivar(_sel.IdPosta);
                Recargar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
