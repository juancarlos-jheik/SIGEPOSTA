using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// Cola de atención del día (Unidad 2): colección enumerable propia.
    /// Orden: 1) quien ya está en atención, 2) Emergencia > Prioritaria > Normal, 3) hora de llegada.
    /// Es el equivalente a la "cola de triaje" de un sistema hospitalario.
    /// </summary>
    public class ColaAtencion : IEnumerable<Cita>
    {
        public const int MinutosPorPaciente = 15;
        private readonly List<Cita> _citas;

        public ColaAtencion(IEnumerable<Cita> citasDelDia)
        {
            _citas = citasDelDia
                .Where(c => c.Estado == EstadoCita.EnCola || c.Estado == EstadoCita.EnAtencion)
                .ToList();
        }

        private IEnumerable<Cita> Ordenada()
        {
            return _citas
                .OrderBy(c => c.Estado == EstadoCita.EnAtencion ? 0 : 1)
                .ThenByDescending(c => (int)c.Prioridad)
                .ThenBy(c => c.HoraLlegada ?? c.FechaHora);
        }

        // Enumerador personalizado (yield return)
        public IEnumerator<Cita> GetEnumerator()
        {
            foreach (Cita c in Ordenada()) yield return c;
        }

        IEnumerator IEnumerable.GetEnumerator() { return GetEnumerator(); }

        /// <summary>Enumerador de pacientes en el orden en que serán atendidos (firma pedida en el enunciado).</summary>
        public IEnumerator<Paciente> ObtenerColaAtencion()
        {
            foreach (Cita c in this) yield return c.Paciente;
        }

        public IEnumerable<Cita> PorConsultorio(string consultorio)
        {
            if (string.IsNullOrEmpty(consultorio)) return this;
            return this.Where(c => c.Consultorio == consultorio);
        }

        /// <summary>Minutos estimados de espera = pacientes por delante en el mismo consultorio × 15 min.</summary>
        public int EsperaEstimadaMinutos(Cita cita)
        {
            if (cita.Estado == EstadoCita.EnAtencion) return 0;
            int delante = this.Where(c => c.Consultorio == cita.Consultorio)
                              .TakeWhile(c => c.IdCita != cita.IdCita)
                              .Count();
            return delante * MinutosPorPaciente;
        }

        public int Total { get { return _citas.Count; } }
    }

    /// <summary>Instantánea calculada en segundo plano por el BackgroundWorker de la cola.</summary>
    public class InstantaneaCola
    {
        public List<Cita> PorLlegar { get; set; }
        public List<Cita> EnCola { get; set; }
        public Dictionary<int, int> EsperaEstimada { get; set; }
        public DateTime Momento { get; set; }
        public double EsperaPromedio { get; set; }
    }
}
