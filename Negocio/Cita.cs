using System;

namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// Cita médica. Sobrecarga de Reprogramar(): nueva fecha/hora, nuevo consultorio, o ambos (Unidad 1).
    /// El ciclo de vida (Programada → EnCola → EnAtencion → Atendida / Cancelada) se controla aquí,
    /// de modo que ninguna otra capa pueda dejar una cita en un estado inválido.
    /// </summary>
    public class Cita
    {
        public int IdCita { get; set; }
        public Paciente Paciente { get; set; }
        /// <summary>Profesional asignado (null en emergencias hasta que alguien atiende).</summary>
        public PersonalSalud Medico { get; set; }
        public int IdPosta { get; set; }
        public DateTime Fecha { get; set; }
        public TimeSpan Hora { get; set; }
        public EstadoCita Estado { get; set; }
        public string Consultorio { get; set; }
        public PrioridadCita Prioridad { get; set; }
        public DateTime? HoraLlegada { get; set; }
        public string TriajeNotas { get; set; }
        public string Motivo { get; set; }

        public Cita()
        {
            Fecha = DateTime.Today;
            Estado = EstadoCita.Programada;
            Consultorio = "Consultorio 1";
            Prioridad = PrioridadCita.Normal;
            TriajeNotas = "";
            Motivo = "";
        }

        public Cita(Paciente paciente, PersonalSalud medico, int idPosta, DateTime fecha, TimeSpan hora, string consultorio) : this()
        {
            if (paciente == null) throw new ArgumentException("Debe indicar el paciente.");
            if (string.IsNullOrWhiteSpace(consultorio)) throw new ArgumentException("Debe indicar el consultorio.");
            if (fecha.Date + hora < DateTime.Now.AddMinutes(-1))
                throw new ArgumentException("No se puede programar una cita en una fecha/hora pasada.");
            Paciente = paciente; Medico = medico; IdPosta = idPosta;
            Fecha = fecha.Date; Hora = hora; Consultorio = consultorio.Trim();
        }

        public DateTime FechaHora { get { return Fecha.Date + Hora; } }

        private void ExigirProgramada()
        {
            if (Estado != EstadoCita.Programada)
                throw new InvalidOperationException("Solo se pueden reprogramar citas en estado Programada (estado actual: " + Estado + ").");
        }

        /// <summary>Sobrecarga 1: nueva fecha y hora.</summary>
        public void Reprogramar(DateTime nuevaFecha, TimeSpan nuevaHora)
        {
            ExigirProgramada();
            if (nuevaFecha.Date + nuevaHora < DateTime.Now) throw new ArgumentException("La nueva fecha/hora no puede estar en el pasado.");
            Fecha = nuevaFecha.Date; Hora = nuevaHora;
        }

        /// <summary>Sobrecarga 2: nuevo consultorio.</summary>
        public void Reprogramar(string nuevoConsultorio)
        {
            ExigirProgramada();
            if (string.IsNullOrWhiteSpace(nuevoConsultorio)) throw new ArgumentException("Debe indicar el consultorio.");
            Consultorio = nuevoConsultorio.Trim();
        }

        /// <summary>Sobrecarga 3: nueva fecha, hora y consultorio.</summary>
        public void Reprogramar(DateTime nuevaFecha, TimeSpan nuevaHora, string nuevoConsultorio)
        {
            Reprogramar(nuevaFecha, nuevaHora);
            Reprogramar(nuevoConsultorio);
        }

        public void Cancelar()
        {
            if (Estado == EstadoCita.Atendida || Estado == EstadoCita.EnAtencion)
                throw new InvalidOperationException("No se puede cancelar una cita en atención o ya atendida.");
            Estado = EstadoCita.Cancelada;
        }

        public void RegistrarLlegada(string triaje)
        {
            if (Estado != EstadoCita.Programada) throw new InvalidOperationException("La cita no está en estado Programada.");
            Estado = EstadoCita.EnCola;
            HoraLlegada = DateTime.Now;
            TriajeNotas = triaje ?? "";
        }

        public void MarcarAtendida()
        {
            if (Estado != EstadoCita.EnAtencion) throw new InvalidOperationException("La cita debe estar EnAtencion para marcarla como atendida.");
            Estado = EstadoCita.Atendida;
        }
    }
}
