using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using SIGEPOSTA.Datos;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Presentacion
{
    /// <summary>
    /// Registro de la atención clínica (BUC-001 / BUC-002).
    ///  RB-001: el diagnóstico debe tener código CIE-10 válido.
    ///  RB-002: diagnóstico y tratamiento se guardan cifrados.
    ///  Al guardar se ejecuta UNA transacción: cita atendida + atención + descuento de stock + movimiento de inventario.
    /// </summary>
    public class FrmAtencion : Form
    {
        private readonly Cita _cita;
        private ComboBox cmbCie, cmbMed;
        private TextBox txtDescripcion, txtTratamiento, txtDestino;
        private NumericUpDown numCant;
        private CheckBox chkDerivar;
        private Label lblFua;
        private DataGridView gridReceta, gridAntecedentes;
        private readonly List<ItemReceta> _receta = new List<ItemReceta>();
        private List<Medicamento> _meds;
        private string _fua;

        public FrmAtencion(Cita cita)
        {
            _cita = cita;
            Paciente p = cita.Paciente;
            Text = "Atención clínica - " + p.NombreCompleto + " (" + p.NumeroHistoriaClinica + ")";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            ClientSize = new Size(960, 640);

            Label cab = new Label();
            cab.Left = 10; cab.Top = 8; cab.Width = 940; cab.Height = 52;
            cab.Font = new Font("Segoe UI", 10F, FontStyle.Bold); cab.ForeColor = UI.Azul;
            cab.Text = p.NombreCompleto + "  |  " + p.ObtenerEdad() + " años (" + p.ObtenerGrupoEtario() + ")  |  " + (p.TieneSIS ? "Asegurado SIS" : "Sin SIS") +
                       (p.Gestante ? "  |  GESTANTE" : "") + "\nPrioridad: " + cita.Prioridad + "  |  Consultorio: " + cita.Consultorio +
                       "  |  Motivo: " + cita.Motivo + "  |  Triaje: " + cita.TriajeNotas;
            Controls.Add(cab);

            Controls.Add(UI.Lbl("Antecedentes (atenciones previas de la historia clínica única)", 10, 66, 500));
            gridAntecedentes = UI.Grid();
            gridAntecedentes.Dock = DockStyle.None; gridAntecedentes.Left = 10; gridAntecedentes.Top = 86; gridAntecedentes.Width = 940; gridAntecedentes.Height = 110;
            Controls.Add(gridAntecedentes);

            // Diagnóstico CIE-10 (RB-001)
            cmbCie = UI.ConEtiqueta(this, "Diagnóstico CIE-10 (escriba código o elija del catálogo)", new ComboBox(), 10, 205, 460);
            cmbCie.DropDownStyle = ComboBoxStyle.DropDown;
            cmbCie.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            cmbCie.AutoCompleteSource = AutoCompleteSource.ListItems;
            foreach (Cie10.Item it in Cie10.Catalogo) cmbCie.Items.Add(it);
            cmbCie.SelectedIndexChanged += delegate
            {
                Cie10.Item it = cmbCie.SelectedItem as Cie10.Item;
                if (it != null) txtDescripcion.Text = it.Descripcion;
            };
            txtDescripcion = UI.ConEtiqueta(this, "Descripción del diagnóstico", new TextBox(), 480, 205, 470);
            txtTratamiento = UI.ConEtiqueta(this, "Tratamiento / indicaciones / procedimientos", new TextBox(), 10, 262, 940);
            txtTratamiento.Multiline = true; txtTratamiento.Height = 56; txtTratamiento.ScrollBars = ScrollBars.Vertical;

            // Receta
            Controls.Add(UI.Lbl("Receta (se descuenta del inventario de esta posta al guardar)", 10, 328, 500));
            cmbMed = UI.Cmb(); cmbMed.Left = 10; cmbMed.Top = 348; cmbMed.Width = 480;
            Controls.Add(cmbMed);
            numCant = new NumericUpDown(); numCant.Left = 500; numCant.Top = 348; numCant.Width = 70; numCant.Minimum = 1; numCant.Maximum = 1000; numCant.Value = 1;
            Controls.Add(numCant);
            Controls.Add(UI.Btn("Agregar", 580, 345, 80, AgregarReceta));
            Controls.Add(UI.Btn("Quitar", 668, 345, 80, QuitarReceta));
            gridReceta = UI.Grid();
            gridReceta.Dock = DockStyle.None; gridReceta.Left = 10; gridReceta.Top = 382; gridReceta.Width = 740; gridReceta.Height = 110;
            Controls.Add(gridReceta);

            chkDerivar = new CheckBox(); chkDerivar.Text = "Derivación / referencia a otro establecimiento (Alt-5a)"; chkDerivar.Left = 10; chkDerivar.Top = 504; chkDerivar.Width = 420;
            chkDerivar.CheckedChanged += delegate { txtDestino.Enabled = chkDerivar.Checked; };
            Controls.Add(chkDerivar);
            txtDestino = new TextBox(); txtDestino.Left = 440; txtDestino.Top = 502; txtDestino.Width = 400; txtDestino.Enabled = false;
            Controls.Add(txtDestino);

            _fua = p.TieneSIS ? "FUA-" + cita.IdPosta.ToString("00") + "-" + DateTime.Today.ToString("yyyyMMdd") + "-" + cita.IdCita.ToString("00000") : "";
            lblFua = UI.Lbl(p.TieneSIS ? "FUA a registrar: " + _fua + "  (vinculado a la historia " + p.NumeroHistoriaClinica + ", RB-002)" : "Paciente sin SIS: no genera FUA.", 10, 538, 700);
            lblFua.ForeColor = Color.DimGray;
            Controls.Add(lblFua);

            Button guardar = UI.Btn("Guardar atención", 690, 590, 140, Guardar);
            guardar.Height = 34;
            Button cancelar = UI.Btn("Cancelar", 840, 590, 110, null);
            cancelar.Height = 34; cancelar.DialogResult = DialogResult.Cancel;
            Controls.Add(guardar); Controls.Add(cancelar);
            CancelButton = cancelar;

            Shown += delegate { CargarDatos(); };
        }

        private void CargarDatos()
        {
            try
            {
                List<Atencion> previas = RepoAtenciones.ListarPorPaciente(_cita.Paciente.IdPaciente);
                if (previas.Count > 0) Auditoria.Registrar("VER_HISTORIA", _cita.Paciente.NumeroHistoriaClinica);
                gridAntecedentes.DataSource = previas.Select(a =>
                {
                    string[] d = ServicioCifrado.DescifrarBase64(a.DiagnosticoCifrado).Split(new char[] { '|' }, 2);
                    return new { Fecha = a.FechaEgreso.ToString("dd/MM/yyyy"), CIE10 = d[0], Diagnostico = d.Length > 1 ? d[1] : "",
                                 Tratamiento = ServicioCifrado.DescifrarBase64(a.TratamientoCifrado), AtendidoPor = a.NombrePersonal };
                }).ToList();
                // Solo medicamentos con stock y no vencidos
                _meds = RepoInventario.Listar(_cita.IdPosta).Where(m => m.StockActual > 0 && !m.EstaVencido).ToList();
                cmbMed.DataSource = _meds;
                RefrescarReceta();
            }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }

        private void RefrescarReceta()
        {
            gridReceta.DataSource = _receta.Select(r => new { Medicamento = r.Nombre, Cantidad = r.Cantidad }).ToList();
        }

        private void AgregarReceta(object s, EventArgs e)
        {
            Medicamento m = cmbMed.SelectedItem as Medicamento;
            if (m == null) return;
            int ya = _receta.Where(r => r.IdMedicamento == m.IdMedicamento).Sum(r => r.Cantidad);
            int cant = (int)numCant.Value;
            if (ya + cant > m.StockActual) { UI.Aviso("Stock insuficiente: quedan " + m.StockActual + " unidad(es) de " + m.Nombre + "."); return; }
            ItemReceta existente = _receta.FirstOrDefault(r => r.IdMedicamento == m.IdMedicamento);
            if (existente != null) existente.Cantidad += cant;
            else _receta.Add(new ItemReceta { IdMedicamento = m.IdMedicamento, Nombre = m.Nombre + " " + m.Presentacion, Cantidad = cant });
            RefrescarReceta();
        }

        private void QuitarReceta(object s, EventArgs e)
        {
            if (gridReceta.CurrentRow == null) return;
            int i = gridReceta.CurrentRow.Index;
            if (i >= 0 && i < _receta.Count) { _receta.RemoveAt(i); RefrescarReceta(); }
        }

        private void Guardar(object s, EventArgs e)
        {
            try
            {
                // RB-001: código CIE-10 obligatorio y válido
                string texto = cmbCie.Text.Trim().ToUpperInvariant();
                string codigo = texto.Split(' ')[0];
                if (!Validador.EsCie10Valido(codigo))
                    throw new ArgumentException("RB-001: todo diagnóstico debe usar un código CIE-10 válido (por ejemplo J06.9, A09, E11.9).");
                string descripcion = txtDescripcion.Text.Trim();
                if (descripcion.Length == 0) throw new ArgumentException("Ingrese la descripción del diagnóstico.");
                if (chkDerivar.Checked && txtDestino.Text.Trim().Length == 0) throw new ArgumentException("Indique el establecimiento de destino de la derivación.");

                Atencion a = new Atencion();
                a.IdCita = _cita.IdCita;
                a.IdPaciente = _cita.Paciente.IdPaciente;
                a.IdPersonal = Sesion.Usuario.IdPersonal.Value;
                a.IdPosta = _cita.IdPosta;
                a.FechaIngreso = _cita.HoraLlegada ?? DateTime.Now;
                a.FechaEgreso = DateTime.Now;
                a.DiagnosticoCifrado = ServicioCifrado.CifrarBase64(codigo + "|" + descripcion);          // datos sensibles: cifrados
                a.TratamientoCifrado = ServicioCifrado.CifrarBase64(txtTratamiento.Text.Trim());
                a.NumeroFUA = _fua;
                a.EsEmergencia = _cita.Prioridad == PrioridadCita.Emergencia;
                a.Derivado = chkDerivar.Checked;
                a.DestinoDerivacion = chkDerivar.Checked ? txtDestino.Text.Trim() : "";

                RepoCitas.RegistrarAtencion(a, _receta, Sesion.Usuario.IdUsuario);   // transacción atómica
                _cita.Paciente.RegistrarAtencion(_cita);                              // actualiza el modelo en memoria (si aplica)
                Auditoria.Registrar("ATENCION", _cita.Paciente.NumeroHistoriaClinica + " / cita " + _cita.IdCita);
                UI.Info("Atención registrada.\nSalida de " + _receta.Count + " medicamento(s) descontada del inventario." + (string.IsNullOrEmpty(_fua) ? "" : "\nFUA: " + _fua));
                DialogResult = DialogResult.OK;
            }
            catch (InvalidOperationException ex) { UI.Error(ex.Message); }
            catch (Exception ex) { UI.Error(UI.MensajeError(ex)); }
        }
    }
}
