using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>Programar, reprogramar y cancelar citas mostrando la disponibilidad del profesional.</summary>
    public class UcCitas : UserControl, IRecargable
    {
        private TextBox txtBuscar, txtMotivo;
        private Label lblPaciente;
        private ComboBox cmbPosta, cmbPersonal, cmbConsultorio;
        private DateTimePicker dtpFecha, dtpVer;
        private DataGridView gridSlots, gridCitas;
        private Paciente _pac;
        private TimeSpan? _horaSel;
        private bool _cargando;

        public UcCitas()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(215, 40, -100);
            Controls.Add(t);

            Panel p = UI.Panel();
            txtBuscar = UI.ConEtiqueta(p, "Paciente: DNI, HC o apellido", new TextBox(), 10, 6, 230);
            p.Controls.Add(UI.Btn("Buscar", 250, 24, 80, BuscarPaciente));
            lblPaciente = UI.Lbl("(ningún paciente seleccionado)", 10, 56, 330);
            lblPaciente.ForeColor = UI.Azul;
            p.Controls.Add(lblPaciente);

            cmbPosta = UI.ConEtiqueta(p, "Posta", UI.Cmb(), 10, 80, 320);
            cmbPersonal = UI.ConEtiqueta(p, "Profesional (médico / enfermería / obstetricia)", UI.Cmb(), 10, 134, 320);
            dtpFecha = UI.ConEtiqueta(p, "Fecha de la cita", UI.Fecha(), 345, 6, 130);
            dtpFecha.MinDate = DateTime.Today; dtpFecha.Value = DateTime.Today;
            cmbConsultorio = UI.ConEtiqueta(p, "Consultorio", new ComboBox(), 345, 62, 200);
            cmbConsultorio.Items.AddRange(new object[] { "Consultorio 1", "Consultorio 2", "Obstetricia", "CRED / Niño sano", "Tópico", "Inmunizaciones" });
            cmbConsultorio.SelectedIndex = 0;
            txtMotivo = UI.ConEtiqueta(p, "Motivo de consulta", new TextBox(), 345, 118, 320);

            p.Controls.Add(UI.Btn("Programar cita", 345, 170, 120, Programar));
            p.Controls.Add(UI.Btn("Reprogramar", 475, 170, 100, Reprogramar));
            p.Controls.Add(UI.Btn("Cancelar cita", 585, 170, 100, Cancelar));

            p.Controls.Add(UI.Lbl("Disponibilidad del profesional (clic en una hora libre)", 700, 6, 330));
            gridSlots = UI.Grid();
            gridSlots.Left = 700; gridSlots.Top = 26; gridSlots.Width = 260; gridSlots.Height = 180;
            gridSlots.Dock = DockStyle.None;
            gridSlots.SelectionChanged += delegate { SeleccionarHora(); };
            p.Controls.Add(gridSlots);
            UI.Fila(t, 0, p);

            Panel f = UI.Panel();
            f.Controls.Add(UI.Lbl("Citas del día:", 10, 11, 90));
            dtpVer = UI.Fecha(); dtpVer.Left = 105; dtpVer.Top = 7; dtpVer.Width = 130; dtpVer.Value = DateTime.Today;
            dtpVer.ValueChanged += delegate { CargarCitas(); };
            f.Controls.Add(dtpVer);
            UI.Fila(t, 1, f);

            gridCitas = UI.Grid();
            gridCitas.SelectionChanged += delegate { CitaSeleccionada(); };
            UI.Fila(t, 2, gridCitas);

            dtpFecha.ValueChanged += delegate { ActualizarDisponibilidad(); };
            cmbPersonal.SelectedIndexChanged += delegate { ActualizarDisponibilidad(); };
            cmbPosta.SelectionChangeCommitted += delegate { CargarPersonal(); CargarCitas(); };
        }

        public void Recargar()
        {
            _cargando = true;
            List<Posta> postas = RepoPostas.Listar(true);
            cmbPosta.DataSource = postas; cmbPosta.DisplayMember = "Nombre";
            foreach (object o in cmbPosta.Items) if (((Posta)o).IdPosta == Sesion.Posta.IdPosta) cmbPosta.SelectedItem = o;
            cmbPosta.Enabled = Sesion.Rol == RolUsuario.Administrador;   // el personal trabaja solo en su posta
            _cargando = false;
            CargarPersonal();
            CargarCitas();
        }

        private Posta PostaActual() { return cmbPosta.SelectedItem as Posta; }

        private void CargarPersonal()
        {
            Posta po = PostaActual();
            if (po == null) return;
            _cargando = true;
            cmbPersonal.DataSource = RepoPersonal.ListarAsistencial(po.IdPosta);
            _cargando = false;
            ActualizarDisponibilidad();
        }

        private void CargarCitas()
        {
            Posta po = PostaActual();
            if (po == null || _cargando) return;
            try
            {
                gridCitas.DataSource = RepoCitas.ListarTabla(po.IdPosta, dtpVer.Value);
                UI.Ocultar(gridCitas, "Id");
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        /// <summary>Muestra las horas libres/ocupadas del profesional elegido en la fecha elegida (turnos de 30 min).</summary>
        private void ActualizarDisponibilidad(int excluirCita = 0)
        {
            if (_cargando) return;
            PersonalSalud ps = cmbPersonal.SelectedItem as PersonalSalud;
            DataTable dt = new DataTable();
            dt.Columns.Add("Hora"); dt.Columns.Add("Estado");
            _horaSel = null;
            if (ps != null)
            {
                try
                {
                    List<TimeSpan> ocupadas = RepoCitas.HorasOcupadas(ps.IdPersonal, dtpFecha.Value, excluirCita);
                    for (int m = 8 * 60; m < 18 * 60; m += 30)
                    {
                        if (m >= 13 * 60 && m < 14 * 60) continue;   // refrigerio
                        TimeSpan h = new TimeSpan(0, m, 0);
                        string estado = ocupadas.Contains(h) ? "Ocupado"
                                      : (dtpFecha.Value.Date + h < DateTime.Now ? "Pasado" : "Libre");
                        dt.Rows.Add(h.ToString(@"hh\:mm"), estado);
                    }
                }
                catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
            }
            gridSlots.DataSource = dt;
            foreach (DataGridViewRow r in gridSlots.Rows)
            {
                string e = Convert.ToString(r.Cells["Estado"].Value);
                if (e == "Ocupado") r.DefaultCellStyle.BackColor = System.Drawing.Color.MistyRose;
                else if (e == "Pasado") r.DefaultCellStyle.ForeColor = System.Drawing.Color.Gray;
                else r.DefaultCellStyle.BackColor = System.Drawing.Color.Honeydew;
            }
            gridSlots.ClearSelection();
        }

        private void SeleccionarHora()
        {
            _horaSel = null;
            if (gridSlots.CurrentRow == null || !gridSlots.CurrentRow.Selected) return;
            if (Convert.ToString(gridSlots.CurrentRow.Cells["Estado"].Value) != "Libre") return;
            _horaSel = TimeSpan.Parse(Convert.ToString(gridSlots.CurrentRow.Cells["Hora"].Value));
        }

        private void BuscarPaciente(object s, EventArgs e)
        {
            try
            {
                if (Contexto.Memoria.PacientesRed.Count == 0) Contexto.Memoria.PacientesRed = RepoPacientes.Listar();
                List<Paciente> r = Contexto.Memoria.BuscarPacientes(txtBuscar.Text, 0).ToList();
                if (txtBuscar.Text.Trim().Length == 0 || r.Count == 0) { UI.Aviso("No se encontró ningún paciente. Regístrelo primero en la pestaña Pacientes."); return; }
                _pac = r.Count == 1 ? r[0] : UI.Elegir("Seleccione el paciente", r);
                if (_pac != null) lblPaciente.Text = _pac.NombreCompleto + "  (" + _pac.NumeroHistoriaClinica + ")";
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Programar(object s, EventArgs e)
        {
            try
            {
                if (_pac == null) throw new ArgumentException("Busque y seleccione un paciente.");
                PersonalSalud ps = cmbPersonal.SelectedItem as PersonalSalud;
                if (ps == null) throw new ArgumentException("Seleccione el profesional.");
                if (!_horaSel.HasValue) throw new ArgumentException("Seleccione una hora LIBRE en la tabla de disponibilidad.");
                Cita c = new Cita(_pac, ps, PostaActual().IdPosta, dtpFecha.Value, _horaSel.Value, cmbConsultorio.Text);
                c.Motivo = txtMotivo.Text.Trim();
                c.Prioridad = _pac.CalcularPrioridad();
                RepoCitas.Programar(c);
                UI.Info("Cita programada para el " + c.Fecha.ToString("dd/MM/yyyy") + " a las " + c.Hora.ToString(@"hh\:mm") + ".");
                txtMotivo.Clear();
                dtpVer.Value = c.Fecha.Date;
                ActualizarDisponibilidad();
                CargarCitas();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        /// <summary>Al elegir una cita, el formulario se posiciona con sus datos para poder reprogramarla.</summary>
        private void CitaSeleccionada()
        {
            int id = UI.IdSeleccionado(gridCitas);
            if (id == 0 || _cargando) return;
            try
            {
                Cita c = RepoCitas.Obtener(id);
                if (c == null || c.Estado != EstadoCita.Programada || c.Medico == null) return;
                _cargando = true;
                foreach (object o in cmbPersonal.Items) if (((PersonalSalud)o).IdPersonal == c.Medico.IdPersonal) cmbPersonal.SelectedItem = o;
                if (c.Fecha >= dtpFecha.MinDate) dtpFecha.Value = c.Fecha;
                cmbConsultorio.Text = c.Consultorio;
                _cargando = false;
                ActualizarDisponibilidad(c.IdCita);
            }
            catch (Exception) { _cargando = false; }
        }

        private void Reprogramar(object s, EventArgs e)
        {
            int id = UI.IdSeleccionado(gridCitas);
            if (id == 0) { UI.Aviso("Seleccione una cita en la lista inferior."); return; }
            try
            {
                Cita c = RepoCitas.Obtener(id);
                DateTime f = dtpFecha.Value.Date;
                bool cambiaFechaHora = _horaSel.HasValue && (f != c.Fecha.Date || _horaSel.Value != c.Hora);
                bool cambiaConsultorio = !string.Equals(cmbConsultorio.Text.Trim(), c.Consultorio, StringComparison.Ordinal);
                // Sobrecarga de Reprogramar() según lo que cambió (Unidad 1)
                if (cambiaFechaHora && cambiaConsultorio) c.Reprogramar(f, _horaSel.Value, cmbConsultorio.Text);
                else if (cambiaFechaHora) c.Reprogramar(f, _horaSel.Value);
                else if (cambiaConsultorio) c.Reprogramar(cmbConsultorio.Text);
                else throw new ArgumentException("Elija una nueva fecha/hora libre o un nuevo consultorio.");
                RepoCitas.ActualizarProgramacion(c);
                UI.Info("Cita reprogramada.");
                dtpVer.Value = c.Fecha;
                CargarCitas();
                ActualizarDisponibilidad();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Cancelar(object s, EventArgs e)
        {
            int id = UI.IdSeleccionado(gridCitas);
            if (id == 0) { UI.Aviso("Seleccione una cita en la lista inferior."); return; }
            if (!UI.Confirmar("¿Cancelar la cita seleccionada?")) return;
            try { RepoCitas.Cancelar(id); CargarCitas(); ActualizarDisponibilidad(); }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
