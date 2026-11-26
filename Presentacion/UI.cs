using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace SIGEPOSTA.Presentacion
{
    public interface IRecargable { void Recargar(); }

    /// <summary>Campo para el diálogo genérico UI.Pedir().</summary>
    public class Campo
    {
        public string Etiqueta;
        public bool Clave;
        public string[] Opciones;   // si no es null se muestra una lista desplegable
        public string Valor = "";
        public Campo(string etiqueta) { Etiqueta = etiqueta; }
        public Campo(string etiqueta, bool clave) { Etiqueta = etiqueta; Clave = clave; }
        public Campo(string etiqueta, string[] opciones) { Etiqueta = etiqueta; Opciones = opciones; }
    }

    /// <summary>Fábrica de controles para armar las pantallas por código (sin archivos Designer).</summary>
    internal static class UI
    {
        public static readonly Color Azul = Color.FromArgb(31, 56, 100);
        public static readonly Color Dorado = Color.FromArgb(191, 144, 0);

        public static Label Lbl(string texto, int x, int y, int w)
        {
            Label l = new Label();
            l.Text = texto; l.Left = x; l.Top = y; l.Width = w; l.Height = 18;
            return l;
        }

        /// <summary>Agrega la etiqueta encima del control y lo ubica en (x, y+18).</summary>
        public static T ConEtiqueta<T>(Control padre, string etiqueta, T c, int x, int y, int w) where T : Control
        {
            Label l = Lbl(etiqueta, x, y, w);
            l.ForeColor = Azul;
            padre.Controls.Add(l);
            c.Left = x; c.Top = y + 18; c.Width = w;
            padre.Controls.Add(c);
            return c;
        }

        public static Button Btn(string texto, int x, int y, int w, EventHandler click)
        {
            Button b = new Button();
            b.Text = texto; b.Left = x; b.Top = y; b.Width = w; b.Height = 30;
            b.FlatStyle = FlatStyle.System;
            if (click != null) b.Click += click;
            return b;
        }

        public static ComboBox Cmb()
        {
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            return c;
        }

        public static DateTimePicker Fecha()
        {
            DateTimePicker d = new DateTimePicker();
            d.Format = DateTimePickerFormat.Custom;
            d.CustomFormat = "dd/MM/yyyy";
            return d;
        }

        public static DataGridView Grid()
        {
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.RowHeadersVisible = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Azul;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(242, 245, 250);
            return g;
        }

        /// <summary>Layout vertical: valor &gt; 0 = alto fijo en píxeles; valor &lt; 0 = porcentaje (-60 = 60 %).</summary>
        public static TableLayoutPanel Filas(params int[] alturas)
        {
            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            t.RowCount = alturas.Length;
            foreach (int a in alturas)
                t.RowStyles.Add(a > 0 ? new RowStyle(SizeType.Absolute, a) : new RowStyle(SizeType.Percent, -a));
            t.Padding = new Padding(0);
            return t;
        }

        public static void Fila(TableLayoutPanel t, int fila, Control c)
        {
            c.Dock = DockStyle.Fill;
            t.Controls.Add(c, 0, fila);
        }

        public static Panel Panel()
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Fill;
            return p;
        }

        public static void Cabeceras(DataGridView g, params string[] pares)
        {
            foreach (string par in pares)
            {
                string[] kv = par.Split('=');
                if (g.Columns.Contains(kv[0])) g.Columns[kv[0]].HeaderText = kv[1];
            }
        }

        public static void Ocultar(DataGridView g, params string[] columnas)
        {
            foreach (string c in columnas) if (g.Columns.Contains(c)) g.Columns[c].Visible = false;
        }

        public static int IdSeleccionado(DataGridView g)
        {
            if (g.CurrentRow == null || !g.Columns.Contains("Id")) return 0;
            object v = g.CurrentRow.Cells["Id"].Value;
            return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v);
        }

        public static void Info(string m) { MessageBox.Show(m, "SIGEPOSTA", MessageBoxButtons.OK, MessageBoxIcon.Information); }
        public static void Aviso(string m) { MessageBox.Show(m, "SIGEPOSTA", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        public static void Error(string m) { MessageBox.Show(m, "SIGEPOSTA", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        public static bool Confirmar(string m) { return MessageBox.Show(m, "SIGEPOSTA", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; }

        /// <summary>Muestra un mensaje de error legible para errores de SQL (clave duplicada, etc.).</summary>
        public static string MensajeError(Exception ex)
        {
            System.Data.SqlClient.SqlException sql = ex as System.Data.SqlClient.SqlException;
            if (sql != null)
            {
                if (sql.Number == 2601 || sql.Number == 2627) return "Ya existe un registro igual (horario ocupado o dato duplicado).";
                if (sql.Number == 547) return "La operación viola una restricción de integridad de la base de datos.";
                if (sql.Number == -1 || sql.Number == 53 || sql.Number == 2) return "No se pudo conectar con SQL Server. Revise la conexión.";
            }
            return ex.Message;
        }

        /// <summary>Diálogo genérico con varios campos. Devuelve null si se cancela.</summary>
        public static string[] Pedir(string titulo, params Campo[] campos)
        {
            using (Form f = new Form())
            {
                f.Text = titulo;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false; f.MinimizeBox = false; f.ShowInTaskbar = false;
                f.ClientSize = new Size(380, 20 + campos.Length * 52 + 56);
                Control[] controles = new Control[campos.Length];
                for (int i = 0; i < campos.Length; i++)
                {
                    Campo c = campos[i];
                    Control ctl;
                    if (c.Opciones != null)
                    {
                        ComboBox cb = Cmb();
                        cb.Items.AddRange(c.Opciones);
                        if (cb.Items.Count > 0) cb.SelectedIndex = 0;
                        ctl = cb;
                    }
                    else
                    {
                        TextBox tb = new TextBox();
                        tb.UseSystemPasswordChar = c.Clave;
                        tb.Text = c.Valor;
                        ctl = tb;
                    }
                    ConEtiqueta(f, c.Etiqueta, ctl, 15, 12 + i * 52, 350);
                    controles[i] = ctl;
                }
                Button ok = Btn("Aceptar", 195, 20 + campos.Length * 52 + 8, 80, null);
                ok.DialogResult = DialogResult.OK;
                Button cancel = Btn("Cancelar", 285, 20 + campos.Length * 52 + 8, 80, null);
                cancel.DialogResult = DialogResult.Cancel;
                f.Controls.Add(ok); f.Controls.Add(cancel);
                f.AcceptButton = ok; f.CancelButton = cancel;
                if (f.ShowDialog() != DialogResult.OK) return null;
                string[] res = new string[campos.Length];
                for (int i = 0; i < campos.Length; i++) res[i] = controles[i].Text;
                return res;
            }
        }

        /// <summary>Lista para elegir un elemento (por ejemplo, cuando una búsqueda devuelve varios pacientes).</summary>
        public static T Elegir<T>(string titulo, IList<T> items) where T : class
        {
            using (Form f = new Form())
            {
                f.Text = titulo;
                f.FormBorderStyle = FormBorderStyle.FixedDialog;
                f.StartPosition = FormStartPosition.CenterParent;
                f.MaximizeBox = false; f.MinimizeBox = false; f.ShowInTaskbar = false;
                f.ClientSize = new Size(480, 340);
                ListBox lb = new ListBox();
                lb.Left = 10; lb.Top = 10; lb.Width = 460; lb.Height = 280;
                foreach (T it in items) lb.Items.Add(it);
                if (lb.Items.Count > 0) lb.SelectedIndex = 0;
                lb.DoubleClick += delegate { if (lb.SelectedItem != null) f.DialogResult = DialogResult.OK; };
                Button ok = Btn("Seleccionar", 290, 298, 90, null); ok.DialogResult = DialogResult.OK;
                Button cancel = Btn("Cancelar", 385, 298, 85, null); cancel.DialogResult = DialogResult.Cancel;
                f.Controls.Add(lb); f.Controls.Add(ok); f.Controls.Add(cancel);
                f.AcceptButton = ok; f.CancelButton = cancel;
                if (f.ShowDialog() != DialogResult.OK) return null;
                return lb.SelectedItem as T;
            }
        }

        public static void MostrarTabla(string titulo, DataTable tabla)
        {
            using (Form f = new Form())
            {
                f.Text = titulo;
                f.StartPosition = FormStartPosition.CenterParent;
                f.Size = new Size(900, 520);
                DataGridView g = Grid();
                g.DataSource = tabla;
                f.Controls.Add(g);
                f.ShowDialog();
            }
        }
    }
}
