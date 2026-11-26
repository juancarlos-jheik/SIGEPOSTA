using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>
    /// Cola de atención del día (Unidad 5):
    ///  - BackgroundWorker: lee la BD y recalcula tiempos de espera SIN congelar la ventana (cada 10 s o al pedirlo).
    ///  - BackgroundWorker con ReportProgress: envío de recordatorios de citas de mañana.
    /// Flujo (BUC-001): Admisión/Enfermería registra la llegada → Cola → Médico/Enfermera/Obstetra atiende.
    /// </summary>
    public class UcCola : UserControl, IRecargable
    {
        private DataGridView gridPorLlegar, gridCola;
        private ComboBox cmbConsultorio;
        private Label lblEstado;
        private ProgressBar barra;
        private ListBox lstRecordatorios;
        private System.Windows.Forms.Timer _timer;
        private readonly BackgroundWorker _wCola = new BackgroundWorker();
        private readonly BackgroundWorker _wRecordatorios = new BackgroundWorker();
        private InstantaneaCola _ultima;
        private Button btnRecordatorios;

        public UcCola()
        {
            Dock = DockStyle.Fill;
            TableLayoutPanel t = UI.Filas(44, 22, -35, 22, -65, 120);
            Controls.Add(t);

            Panel barraSup = UI.Panel();
            barraSup.Controls.Add(UI.Lbl("Consultorio:", 10, 14, 75));
            cmbConsultorio = UI.Cmb(); cmbConsultorio.Left = 90; cmbConsultorio.Top = 10; cmbConsultorio.Width = 160;
            cmbConsultorio.SelectionChangeCommitted += delegate { PintarCola(); };
            barraSup.Controls.Add(cmbConsultorio);
            Button bLlegada = UI.Btn("Registrar llegada", 265, 7, 130, RegistrarLlegada);
            bLlegada.Enabled = Permisos.RegistraLlegada(Sesion.Rol);
            Button bEmerg = UI.Btn("Emergencia", 400, 7, 100, Emergencia);
            bEmerg.Enabled = Permisos.RegistraLlegada(Sesion.Rol);
            Button bAtender = UI.Btn("Atender siguiente / seleccionado", 505, 7, 210, Atender);
            bAtender.Enabled = Permisos.AtiendePacientes(Sesion.Rol);
            Button bCancelar = UI.Btn("Cancelar cita", 720, 7, 100, CancelarCita);
            bCancelar.Enabled = Permisos.RegistraLlegada(Sesion.Rol);
            btnRecordatorios = UI.Btn("Enviar recordatorios de mañana", 825, 7, 200, EnviarRecordatorios);
            btnRecordatorios.Enabled = Permisos.RegistraLlegada(Sesion.Rol);
            barraSup.Controls.Add(bLlegada); barraSup.Controls.Add(bEmerg); barraSup.Controls.Add(bAtender);
            barraSup.Controls.Add(bCancelar); barraSup.Controls.Add(btnRecordatorios);
            UI.Fila(t, 0, barraSup);

            lblEstado = UI.Lbl("Citas programadas de hoy (pendientes de llegada)", 8, 4, 900);
            lblEstado.ForeColor = UI.Azul; lblEstado.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            UI.Fila(t, 1, lblEstado);
            gridPorLlegar = UI.Grid();
            UI.Fila(t, 2, gridPorLlegar);

            Label l2 = UI.Lbl("Cola de atención (orden: en atención → emergencia → prioritarios → hora de llegada)", 8, 4, 900);
            l2.ForeColor = UI.Azul; l2.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            UI.Fila(t, 3, l2);
            gridCola = UI.Grid();
            UI.Fila(t, 4, gridCola);

            Panel rec = UI.Panel();
            barra = new ProgressBar(); barra.Left = 8; barra.Top = 4; barra.Width = 400; barra.Height = 16;
            rec.Controls.Add(barra);
            lstRecordatorios = new ListBox(); lstRecordatorios.Left = 8; lstRecordatorios.Top = 24; lstRecordatorios.Width = 1000; lstRecordatorios.Height = 90;
            lstRecordatorios.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            rec.Controls.Add(lstRecordatorios);
            UI.Fila(t, 5, rec);

            // --- BackgroundWorker de la cola
            _wCola.DoWork += delegate(object s, DoWorkEventArgs e) { e.Result = ActualizarColaAtencion((int)e.Argument); };
            _wCola.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                if (e.Error != null) { lblEstado.Text = "Error al actualizar la cola: " + UI.MensajeError(e.Error); return; }
                _ultima = (InstantaneaCola)e.Result;
                PintarCola();
            };

            // --- BackgroundWorker de recordatorios (con progreso)
            _wRecordatorios.WorkerReportsProgress = true;
            _wRecordatorios.DoWork += RecordatoriosDoWork;
            _wRecordatorios.ProgressChanged += delegate(object s, ProgressChangedEventArgs e)
            {
                barra.Value = Math.Min(100, e.ProgressPercentage);
                lstRecordatorios.Items.Add((string)e.UserState);
                lstRecordatorios.TopIndex = lstRecordatorios.Items.Count - 1;
            };
            _wRecordatorios.RunWorkerCompleted += delegate(object s, RunWorkerCompletedEventArgs e)
            {
                btnRecordatorios.Enabled = Permisos.RegistraLlegada(Sesion.Rol);
                if (e.Error != null) lstRecordatorios.Items.Add("Error: " + UI.MensajeError(e.Error));
                else lstRecordatorios.Items.Add("Proceso finalizado: " + e.Result);
                barra.Value = 100;
            };

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 10000;
            _timer.Tick += delegate { Refrescar(); };
            VisibleChanged += delegate { if (Visible) { Refrescar(); _timer.Start(); } else _timer.Stop(); };
        }

        public void Recargar() { Refrescar(); }

        private void Refrescar()
        {
            if (Sesion.Posta == null || _wCola.IsBusy) return;
            _wCola.RunWorkerAsync(Sesion.Posta.IdPosta);
        }

        /// <summary>Se ejecuta en el hilo secundario: consulta la BD y calcula posiciones y tiempos de espera.</summary>
        private InstantaneaCola ActualizarColaAtencion(int idPosta)
        {
            List<Cita> citas = RepoCitas.ListarDelDia(idPosta, DateTime.Today);
            Contexto.Memoria.CitasDelDia = citas;
            ColaAtencion cola = new ColaAtencion(citas);
            InstantaneaCola r = new InstantaneaCola();
            r.Momento = DateTime.Now;
            r.PorLlegar = citas.Where(c => c.Estado == EstadoCita.Programada).OrderBy(c => c.Hora).ToList();
            r.EnCola = cola.ToList();
            r.EsperaEstimada = r.EnCola.ToDictionary(c => c.IdCita, c => cola.EsperaEstimadaMinutos(c));
            var esperando = r.EnCola.Where(c => c.Estado == EstadoCita.EnCola && c.HoraLlegada.HasValue).ToList();
            r.EsperaPromedio = esperando.Count == 0 ? 0 : esperando.Average(c => (DateTime.Now - c.HoraLlegada.Value).TotalMinutes);
            return r;
        }

        private void PintarCola()
        {
            if (_ultima == null) return;
            // Lista de consultorios (para el filtro)
            string previo = cmbConsultorio.SelectedItem as string;
            List<string> consultorios = new List<string>();
            consultorios.Add("(Todos)");
            consultorios.AddRange(_ultima.EnCola.Select(c => c.Consultorio).Distinct().OrderBy(x => x));
            if (cmbConsultorio.Items.Count != consultorios.Count) { cmbConsultorio.DataSource = consultorios; if (previo != null && consultorios.Contains(previo)) cmbConsultorio.SelectedItem = previo; }
            string filtro = cmbConsultorio.SelectedIndex > 0 ? (string)cmbConsultorio.SelectedItem : null;

            int idPrev1 = UI.IdSeleccionado(gridPorLlegar), idPrev2 = UI.IdSeleccionado(gridCola);

            DataTable t1 = new DataTable();
            t1.Columns.Add("Id", typeof(int)); t1.Columns.Add("Hora"); t1.Columns.Add("Paciente"); t1.Columns.Add("HC");
            t1.Columns.Add("Profesional"); t1.Columns.Add("Consultorio"); t1.Columns.Add("Motivo");
            foreach (Cita c in _ultima.PorLlegar)
                t1.Rows.Add(c.IdCita, c.Hora.ToString(@"hh\:mm"), c.Paciente.NombreCompleto, c.Paciente.NumeroHistoriaClinica,
                            c.Medico == null ? "" : c.Medico.NombreCompleto, c.Consultorio, c.Motivo);
            gridPorLlegar.DataSource = t1;
            UI.Ocultar(gridPorLlegar, "Id");

            DataTable t2 = new DataTable();
            t2.Columns.Add("Id", typeof(int)); t2.Columns.Add("N°", typeof(int)); t2.Columns.Add("Prioridad"); t2.Columns.Add("Paciente");
            t2.Columns.Add("HC"); t2.Columns.Add("Llegada"); t2.Columns.Add("Consultorio"); t2.Columns.Add("Espera (min)", typeof(int));
            t2.Columns.Add("Espera estimada (min)", typeof(int)); t2.Columns.Add("Estado"); t2.Columns.Add("Triaje");
            int n = 0;
            foreach (Cita c in _ultima.EnCola)
            {
                if (filtro != null && c.Consultorio != filtro) continue;
                n++;
                int espera = c.HoraLlegada.HasValue ? (int)(_ultima.Momento - c.HoraLlegada.Value).TotalMinutes : 0;
                t2.Rows.Add(c.IdCita, n, c.Prioridad.ToString(), c.Paciente.NombreCompleto, c.Paciente.NumeroHistoriaClinica,
                            c.HoraLlegada.HasValue ? c.HoraLlegada.Value.ToString("HH:mm") : "", c.Consultorio, espera,
                            _ultima.EsperaEstimada[c.IdCita], c.Estado == EstadoCita.EnAtencion ? "En atención" : "En espera", c.TriajeNotas);
            }
            gridCola.DataSource = t2;
            UI.Ocultar(gridCola, "Id");
            foreach (DataGridViewRow r in gridCola.Rows)
            {
                string pr = Convert.ToString(r.Cells["Prioridad"].Value);
                if (pr == "Emergencia") r.DefaultCellStyle.BackColor = Color.MistyRose;
                else if (pr == "Prioritaria") r.DefaultCellStyle.BackColor = Color.LemonChiffon;
                if (Convert.ToString(r.Cells["Estado"].Value) == "En atención") r.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            }
            Reseleccionar(gridPorLlegar, idPrev1); Reseleccionar(gridCola, idPrev2);
            lblEstado.Text = "Pendientes de llegada: " + _ultima.PorLlegar.Count + "   |   En cola: " + _ultima.EnCola.Count(c => c.Estado == EstadoCita.EnCola) +
                             "   |   Espera promedio: " + Math.Round(_ultima.EsperaPromedio) + " min   |   Actualizado " + _ultima.Momento.ToString("HH:mm:ss");
        }

        private static void Reseleccionar(DataGridView g, int id)
        {
            if (id == 0) { g.ClearSelection(); return; }
            foreach (DataGridViewRow r in g.Rows)
                if (Convert.ToInt32(r.Cells["Id"].Value) == id) { r.Selected = true; g.CurrentCell = r.Cells[1]; return; }
        }

        private void RegistrarLlegada(object s, EventArgs e)
        {
            int id = UI.IdSeleccionado(gridPorLlegar);
            if (id == 0) { UI.Aviso("Seleccione una cita en la tabla superior (pendientes de llegada)."); return; }
            string[] r = UI.Pedir("Registrar llegada y triaje", new Campo("Triaje (T°, PA, FC, peso...) - opcional"));
            if (r == null) return;
            try
            {
                Cita c = RepoCitas.Obtener(id);
                RepoCitas.RegistrarLlegada(id, c.Paciente.CalcularPrioridad(), r[0].Trim());
                Refrescar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Emergencia(object s, EventArgs e)
        {
            string[] r = UI.Pedir("Registrar emergencia (prioridad inmediata)", new Campo("DNI del paciente (debe estar registrado)"), new Campo("Motivo / signos de alarma"));
            if (r == null) return;
            try
            {
                Paciente p = RepoPacientes.BuscarPorDni(r[0].Trim());
                if (p == null) { UI.Aviso("No existe un paciente con ese DNI. Regístrelo primero en la pestaña Pacientes."); return; }
                RepoCitas.CrearEmergencia(p.IdPaciente, Sesion.Posta.IdPosta, "Tópico de emergencia", r[1].Trim());
                Auditoria.Registrar("EMERGENCIA", p.NumeroHistoriaClinica);
                Refrescar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void CancelarCita(object s, EventArgs e)
        {
            int id = UI.IdSeleccionado(gridCola) != 0 ? UI.IdSeleccionado(gridCola) : UI.IdSeleccionado(gridPorLlegar);
            if (id == 0) return;
            if (!UI.Confirmar("¿Cancelar la cita seleccionada?")) return;
            try { RepoCitas.Cancelar(id); Refrescar(); }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void Atender(object s, EventArgs e)
        {
            if (Sesion.Usuario.IdPersonal == null) { UI.Aviso("Solo el personal asistencial puede registrar atenciones."); return; }
            int id = UI.IdSeleccionado(gridCola);
            if (id == 0 && gridCola.Rows.Count > 0)   // sin selección → el siguiente de la cola
            {
                foreach (DataGridViewRow r in gridCola.Rows)
                    if (Convert.ToString(r.Cells["Estado"].Value) == "En espera") { id = Convert.ToInt32(r.Cells["Id"].Value); break; }
            }
            if (id == 0) { UI.Aviso("No hay pacientes en espera."); return; }
            try
            {
                if (!RepoCitas.IniciarAtencion(id)) { UI.Aviso("Este paciente ya está siendo atendido o no está en cola."); Refrescar(); return; }
                Cita c = RepoCitas.Obtener(id);
                using (FrmAtencion f = new FrmAtencion(c))
                {
                    if (f.ShowDialog(this) != DialogResult.OK) RepoCitas.LiberarAtencion(id);
                }
                Refrescar();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        // ---------------------------------------------------- recordatorios
        private void EnviarRecordatorios(object s, EventArgs e)
        {
            if (_wRecordatorios.IsBusy) return;
            lstRecordatorios.Items.Clear(); barra.Value = 0;
            btnRecordatorios.Enabled = false;
            _wRecordatorios.RunWorkerAsync(Sesion.Posta.IdPosta);
        }

        /// <summary>Hilo secundario: recorre las citas de mañana y "envía" el recordatorio (simulado; aquí se conectaría un SMS/WhatsApp).</summary>
        private void RecordatoriosDoWork(object s, DoWorkEventArgs e)
        {
            int idPosta = (int)e.Argument;
            List<Cita> manana = RepoCitas.ListarDelDia(idPosta, DateTime.Today.AddDays(1)).Where(c => c.Estado == EstadoCita.Programada).ToList();
            int enviados = 0, sinTelefono = 0;
            for (int i = 0; i < manana.Count; i++)
            {
                Cita c = manana[i];
                Thread.Sleep(600);   // simula la latencia de un servicio de mensajería
                string msg;
                if (string.IsNullOrEmpty(c.Paciente.Telefono)) { sinTelefono++; msg = "(sin teléfono) " + c.Paciente.NombreCompleto; }
                else
                {
                    enviados++;
                    msg = "SMS a " + c.Paciente.Telefono + ": " + c.Paciente.NombreCompleto + ", mañana " + c.Hora.ToString(@"hh\:mm") + " en " + c.Consultorio;
                }
                ((BackgroundWorker)s).ReportProgress((i + 1) * 100 / manana.Count, msg);
            }
            e.Result = manana.Count == 0 ? "no hay citas programadas para mañana." : enviados + " recordatorio(s) enviados, " + sinTelefono + " sin teléfono.";
        }
    }
}
