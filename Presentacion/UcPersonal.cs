using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Registro de personal de salud (médicos, enfermeros, obstetras, técnicos y administrativos) y sus usuarios.</summary>
    public class UcPersonal : UserControl, IRecargable
    {
        private TextBox txtDni, txtNombres, txtApellidos, txtTelefono, txtColegiatura, txtEspecialidad;
        private DateTimePicker dtpNac;
        private ComboBox cmbSexo, cmbCargo, cmbPosta, cmbFiltro;
        private DataGridView grid;
        private Button btnBaja;
        private List<PersonalSalud> _lista = new List<PersonalSalud>();
        private List<Posta> _postas = new List<Posta>();
        private PersonalSalud _sel;

        public UcPersonal()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(190, 34, -100);
            Controls.Add(t);
            Panel p = UI.Panel();
            txtDni = UI.ConEtiqueta(p, "DNI", new TextBox(), 10, 6, 110);
            txtDni.MaxLength = 8;
            txtNombres = UI.ConEtiqueta(p, "Nombres", new TextBox(), 130, 6, 200);
            txtApellidos = UI.ConEtiqueta(p, "Apellidos", new TextBox(), 340, 6, 220);
            dtpNac = UI.ConEtiqueta(p, "Fecha de nacimiento", UI.Fecha(), 570, 6, 130);
            dtpNac.Value = DateTime.Today.AddYears(-30);
            cmbSexo = UI.ConEtiqueta(p, "Sexo", UI.Cmb(), 710, 6, 100);
            cmbSexo.Items.AddRange(new object[] { "Masculino", "Femenino" }); cmbSexo.SelectedIndex = 0;
            txtTelefono = UI.ConEtiqueta(p, "Teléfono", new TextBox(), 820, 6, 110);

            cmbCargo = UI.ConEtiqueta(p, "Cargo", UI.Cmb(), 10, 62, 150);
            cmbCargo.Items.AddRange(new object[] { "Medico", "Enfermero", "Obstetra", "Tecnico", "Administrativo" });
            cmbCargo.SelectedIndex = 0;
            txtColegiatura = UI.ConEtiqueta(p, "Cód. colegiatura (CMP/CEP/COP)", new TextBox(), 170, 62, 190);
            txtEspecialidad = UI.ConEtiqueta(p, "Especialidad / área asignada", new TextBox(), 370, 62, 220);
            cmbPosta = UI.ConEtiqueta(p, "Posta asignada", UI.Cmb(), 600, 62, 330);

            p.Controls.Add(UI.Btn("Nuevo", 10, 128, 90, delegate { Limpiar(); }));
            p.Controls.Add(UI.Btn("Guardar", 110, 128, 90, Guardar));
            btnBaja = UI.Btn("Dar de baja", 210, 128, 110, CambiarEstado);
            p.Controls.Add(btnBaja);
            p.Controls.Add(UI.Btn("Crear usuario...", 330, 128, 130, CrearUsuario));
            p.Controls.Add(UI.Btn("Ver usuarios", 470, 128, 110, delegate { UI.MostrarTabla("Usuarios del sistema", RepoUsuarios.ListarTabla()); }));
            UI.Fila(t, 0, p);

            Panel f = UI.Panel();
            f.Controls.Add(UI.Lbl("Mostrar personal de:", 10, 9, 120));
            cmbFiltro = UI.Cmb(); cmbFiltro.Left = 135; cmbFiltro.Top = 5; cmbFiltro.Width = 330;
            cmbFiltro.SelectionChangeCommitted += delegate { Recargar(); };
            f.Controls.Add(cmbFiltro);
            UI.Fila(t, 1, f);

            grid = UI.Grid();
            grid.SelectionChanged += delegate { SeleccionarFila(); };
            UI.Fila(t, 2, grid);
        }

        public void Recargar()
        {
            _postas = RepoPostas.Listar(true);
            object filtroPrevio = cmbFiltro.SelectedItem;
            List<object> items = new List<object>();
            items.Add("Todas las postas");
            items.AddRange(_postas.Cast<object>());
            cmbFiltro.DataSource = items;
            if (filtroPrevio != null && items.Contains(filtroPrevio)) cmbFiltro.SelectedItem = filtroPrevio;
            cmbPosta.DataSource = new List<Posta>(_postas);
            cmbPosta.DisplayMember = "Nombre";
            Posta filtro = cmbFiltro.SelectedItem as Posta;
            _lista = RepoPersonal.Listar(filtro == null ? 0 : filtro.IdPosta, false);
            grid.DataSource = _lista.Select(x => new
            {
                Id = x.IdPersonal, DNI = x.DniEnmascarado, Apellidos = x.Apellidos, Nombres = x.Nombres, Cargo = x.Cargo.ToString(),
                Colegiatura = x.CodigoColegiatura, Especialidad = x.EspecialidadOArea, Posta = x.PostaAsignada, Estado = x.Activo ? "Activo" : "De baja"
            }).ToList();
            UI.Ocultar(grid, "Id");
            SeleccionarFila();
        }

        private void SeleccionarFila()
        {
            int id = UI.IdSeleccionado(grid);
            _sel = _lista.FirstOrDefault(x => x.IdPersonal == id);
            if (_sel == null) { btnBaja.Enabled = false; return; }
            txtDni.Text = _sel.Dni; txtDni.Enabled = false;
            txtNombres.Text = _sel.Nombres; txtApellidos.Text = _sel.Apellidos; dtpNac.Value = _sel.FechaNacimiento;
            cmbSexo.SelectedIndex = _sel.Sexo == "F" ? 1 : 0; txtTelefono.Text = _sel.Telefono;
            cmbCargo.SelectedItem = _sel.Cargo.ToString(); cmbCargo.Enabled = false;
            txtColegiatura.Text = _sel.CodigoColegiatura; txtEspecialidad.Text = _sel.EspecialidadOArea;
            foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == _sel.IdPosta) cmbPosta.SelectedItem = o;
            btnBaja.Enabled = true; btnBaja.Text = _sel.Activo ? "Dar de baja" : "Reactivar";
        }

        private void Limpiar()
        {
            _sel = null; grid.ClearSelection();
            txtDni.Clear(); txtDni.Enabled = true; txtNombres.Clear(); txtApellidos.Clear(); txtTelefono.Clear();
            txtColegiatura.Clear(); txtEspecialidad.Clear(); cmbCargo.Enabled = true; btnBaja.Enabled = false;
            dtpNac.Value = DateTime.Today.AddYears(-30); txtDni.Focus();
        }

        private void Guardar(object s, EventArgs e)
        {
            try
            {
                Posta posta = cmbPosta.SelectedItem as Posta;
                if (posta == null) throw new ArgumentException("Seleccione la posta asignada.");
                PersonalSalud p = _sel ?? PersonalSalud.Crear((CargoPersonal)Enum.Parse(typeof(CargoPersonal), (string)cmbCargo.SelectedItem));
                if (_sel == null) p.Dni = txtDni.Text.Trim();      // las validaciones están en el set de la clase Persona
                p.Nombres = txtNombres.Text; p.Apellidos = txtApellidos.Text; p.FechaNacimiento = dtpNac.Value;
                p.Sexo = cmbSexo.SelectedIndex == 1 ? "F" : "M"; p.Telefono = txtTelefono.Text.Trim();
                p.CodigoColegiatura = txtColegiatura.Text.Trim(); p.EspecialidadOArea = txtEspecialidad.Text.Trim(); p.IdPosta = posta.IdPosta;
                if (_sel == null) RepoPersonal.Insertar(p); else RepoPersonal.Actualizar(p);
                UI.Info("Personal guardado correctamente.");
                Recargar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void CambiarEstado(object s, EventArgs e)
        {
            if (_sel == null) return;
            try { RepoPersonal.CambiarEstado(_sel.IdPersonal, !_sel.Activo); Recargar(); }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void CrearUsuario(object s, EventArgs e)
        {
            if (_sel == null) { UI.Aviso("Seleccione primero a un miembro del personal en la lista."); return; }
            RolUsuario sugerido;
            switch (_sel.Cargo)
            {
                case CargoPersonal.Medico: sugerido = RolUsuario.Medico; break;
                case CargoPersonal.Obstetra: sugerido = RolUsuario.Obstetra; break;
                case CargoPersonal.Administrativo: sugerido = RolUsuario.Admision; break;
                default: sugerido = RolUsuario.Enfermera; break;
            }
            string[] r = UI.Pedir("Crear usuario para " + _sel.NombreCompleto,
                new Campo("Nombre de usuario (mín. 4 caracteres)"), new Campo("Contraseña (mín. 6 caracteres)", true),
                new Campo("Rol", Enum.GetNames(typeof(RolUsuario)).Where(n => n != "Administrador").ToArray()));
            if (r == null) return;
            try
            {
                RepoUsuarios.Crear(r[0], r[1], (RolUsuario)Enum.Parse(typeof(RolUsuario), r[2]), _sel.IdPersonal);
                Auditoria.Registrar("USUARIO_CREADO", r[0]);
                UI.Info("Usuario creado. Rol sugerido para este cargo: " + sugerido + ".");
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
