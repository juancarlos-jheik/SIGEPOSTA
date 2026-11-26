using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>
    /// Registro de pacientes y búsqueda en memoria con LINQ (Unidad 2).
    /// Al escribir un DNI ya registrado se carga la historia existente: así NO se duplican historias entre postas.
    /// </summary>
    public class UcPacientes : UserControl, IRecargable
    {
        private TextBox txtDni, txtNombres, txtApellidos, txtTelefono, txtDireccion, txtBuscar;
        private DateTimePicker dtpNac;
        private ComboBox cmbSexo, cmbPosta, cmbFiltroPosta;
        private CheckBox chkSis, chkGestante;
        private Label lblHistoria;
        private Button btnGuardar, btnHistoria;
        private DataGridView grid;
        private List<Posta> _postas = new List<Posta>();
        private Paciente _sel;

        public UcPacientes()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(200, 38, -100);
            Controls.Add(t);
            Panel p = UI.Panel();
            txtDni = UI.ConEtiqueta(p, "DNI (8 dígitos)", new TextBox(), 10, 6, 110);
            txtDni.MaxLength = 8;
            txtDni.Leave += BuscarExistente;
            txtNombres = UI.ConEtiqueta(p, "Nombres", new TextBox(), 130, 6, 200);
            txtApellidos = UI.ConEtiqueta(p, "Apellidos", new TextBox(), 340, 6, 220);
            dtpNac = UI.ConEtiqueta(p, "Fecha de nacimiento", UI.Fecha(), 570, 6, 130);
            dtpNac.Value = DateTime.Today.AddYears(-25);
            cmbSexo = UI.ConEtiqueta(p, "Sexo", UI.Cmb(), 710, 6, 100);
            cmbSexo.Items.AddRange(new object[] { "Masculino", "Femenino" }); cmbSexo.SelectedIndex = 0;
            cmbSexo.SelectedIndexChanged += delegate { chkGestante.Enabled = cmbSexo.SelectedIndex == 1; if (!chkGestante.Enabled) chkGestante.Checked = false; };
            txtTelefono = UI.ConEtiqueta(p, "Teléfono", new TextBox(), 820, 6, 110);

            txtDireccion = UI.ConEtiqueta(p, "Dirección", new TextBox(), 10, 62, 320);
            cmbPosta = UI.ConEtiqueta(p, "Posta asignada", UI.Cmb(), 340, 62, 300);
            chkSis = new CheckBox(); chkSis.Text = "Asegurado SIS"; chkSis.Left = 655; chkSis.Top = 82; chkSis.Width = 120;
            chkGestante = new CheckBox(); chkGestante.Text = "Gestante"; chkGestante.Left = 785; chkGestante.Top = 82; chkGestante.Width = 100; chkGestante.Enabled = false;
            p.Controls.Add(chkSis); p.Controls.Add(chkGestante);

            lblHistoria = UI.Lbl("Historia clínica: (nueva)", 10, 128, 420);
            lblHistoria.ForeColor = UI.Azul;
            p.Controls.Add(lblHistoria);

            btnGuardar = UI.Btn("Guardar", 10, 155, 100, Guardar);
            p.Controls.Add(UI.Btn("Nuevo", 120, 155, 90, delegate { Limpiar(); }));
            btnHistoria = UI.Btn("Ver historia clínica", 220, 155, 150, VerHistoria);
            p.Controls.Add(btnHistoria);
            p.Controls.Add(btnGuardar);
            btnGuardar.Enabled = Permisos.EditaPacientes(Sesion.Rol);
            btnHistoria.Enabled = Permisos.VeDatosClinicos(Sesion.Rol);
            UI.Fila(t, 0, p);

            Panel b = UI.Panel();
            b.Controls.Add(UI.Lbl("Buscar (DNI, HC o nombre):", 10, 11, 160));
            txtBuscar = new TextBox(); txtBuscar.Left = 175; txtBuscar.Top = 8; txtBuscar.Width = 240;
            txtBuscar.TextChanged += delegate { Filtrar(); };
            b.Controls.Add(txtBuscar);
            b.Controls.Add(UI.Lbl("Posta:", 430, 11, 45));
            cmbFiltroPosta = UI.Cmb(); cmbFiltroPosta.Left = 478; cmbFiltroPosta.Top = 8; cmbFiltroPosta.Width = 300;
            cmbFiltroPosta.SelectionChangeCommitted += delegate { Filtrar(); };
            b.Controls.Add(cmbFiltroPosta);
            UI.Fila(t, 1, b);

            grid = UI.Grid();
            grid.SelectionChanged += delegate { SeleccionarFila(); };
            UI.Fila(t, 2, grid);
        }

        public void Recargar()
        {
            _postas = RepoPostas.Listar(true);
            List<object> items = new List<object>();
            items.Add("Toda la red");
            items.AddRange(_postas.Cast<object>());
            cmbFiltroPosta.DataSource = items;
            cmbPosta.DataSource = new List<Posta>(_postas);
            cmbPosta.DisplayMember = "Nombre";
            foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == Sesion.Posta.IdPosta) cmbPosta.SelectedItem = o;
            Contexto.Memoria.PacientesRed = RepoPacientes.Listar();     // List<Paciente> en memoria
            Filtrar();
        }

        private void Filtrar()
        {
            Posta f = cmbFiltroPosta.SelectedItem as Posta;
            var lista = Contexto.Memoria.BuscarPacientes(txtBuscar.Text, f == null ? 0 : f.IdPosta).ToList();   // LINQ
            grid.DataSource = lista.Select(x => new
            {
                Id = x.IdPaciente, HC = x.NumeroHistoriaClinica, DNI = x.DniEnmascarado, Apellidos = x.Apellidos, Nombres = x.Nombres,
                Edad = x.ObtenerEdad(), Grupo = x.ObtenerGrupoEtario().ToString(), SIS = x.TieneSIS ? "Sí" : "No",
                Posta = x.PostaAsignada, Atenciones = x.TotalAtenciones
            }).ToList();
            UI.Ocultar(grid, "Id");
        }

        private void SeleccionarFila()
        {
            int id = UI.IdSeleccionado(grid);
            Paciente p = Contexto.Memoria.PacientesRed.FirstOrDefault(x => x.IdPaciente == id);
            if (p != null) Cargar(p);
        }

        private void Cargar(Paciente p)
        {
            _sel = p;
            txtDni.Text = p.Dni; txtDni.Enabled = false;
            txtNombres.Text = p.Nombres; txtApellidos.Text = p.Apellidos; dtpNac.Value = p.FechaNacimiento;
            cmbSexo.SelectedIndex = p.Sexo == "F" ? 1 : 0; txtTelefono.Text = p.Telefono; txtDireccion.Text = p.Direccion;
            chkSis.Checked = p.TieneSIS; chkGestante.Checked = p.Gestante;
            foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == p.IdPostaAsignada) cmbPosta.SelectedItem = o;
            lblHistoria.Text = "Historia clínica: " + p.NumeroHistoriaClinica + "  |  Posta: " + p.PostaAsignada + "  |  " + p.ObtenerGrupoEtario();
        }

        private void BuscarExistente(object s, EventArgs e)
        {
            if (_sel != null || !Validador.EsDniValido(txtDni.Text.Trim())) return;
            try
            {
                Paciente existente = RepoPacientes.BuscarPorDni(txtDni.Text.Trim());
                if (existente == null) return;
                UI.Aviso("Este DNI ya tiene historia clínica " + existente.NumeroHistoriaClinica + " (posta " + existente.PostaAsignada +
                         ").\nSe cargaron sus datos: no se permite duplicar historias. Si el paciente cambió de posta, edite la posta asignada y guarde.");
                Cargar(existente);
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Limpiar()
        {
            _sel = null; grid.ClearSelection();
            txtDni.Clear(); txtDni.Enabled = true; txtNombres.Clear(); txtApellidos.Clear(); txtTelefono.Clear(); txtDireccion.Clear();
            chkSis.Checked = false; chkGestante.Checked = false; dtpNac.Value = DateTime.Today.AddYears(-25);
            lblHistoria.Text = "Historia clínica: (nueva)"; txtDni.Focus();
        }

        private void Guardar(object s, EventArgs e)
        {
            try
            {
                Posta posta = cmbPosta.SelectedItem as Posta;
                if (posta == null) throw new ArgumentException("Seleccione la posta asignada.");
                Paciente p = _sel ?? new Paciente();
                if (_sel == null) p.Dni = txtDni.Text.Trim();
                p.Nombres = txtNombres.Text; p.Apellidos = txtApellidos.Text; p.FechaNacimiento = dtpNac.Value;
                p.Sexo = cmbSexo.SelectedIndex == 1 ? "F" : "M"; p.Telefono = txtTelefono.Text.Trim();
                p.Direccion = txtDireccion.Text.Trim(); p.IdPostaAsignada = posta.IdPosta;
                p.TieneSIS = chkSis.Checked; p.Gestante = chkGestante.Checked;
                bool nuevo = _sel == null;
                if (nuevo) RepoPacientes.Insertar(p); else RepoPacientes.Actualizar(p);
                UI.Info(nuevo ? "Paciente registrado. Historia clínica N° " + p.NumeroHistoriaClinica : "Datos del paciente actualizados.");
                Limpiar();
                Recargar();
            }
            catch (DuplicadoException ex) { UI.Aviso(ex.Message); }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void VerHistoria(object s, EventArgs e)
        {
            if (_sel == null) { UI.Aviso("Seleccione un paciente de la lista."); return; }
            using (FrmHistoria f = new FrmHistoria(_sel)) f.ShowDialog(this);
        }
    }
}
