using System;

namespace SIGEPOSTA.Negocio
{
    /// <summary>Paciente de la red de postas. Hereda de Persona. Tiene UNA historia clínica única en toda la red.</summary>
    [Serializable]
    public class Paciente : Persona
    {
        public int IdPaciente { get; set; }
        public string NumeroHistoriaClinica { get; set; }
        public string Direccion { get; set; }
        public int IdPostaAsignada { get; set; }
        public string PostaAsignada { get; set; }
        public bool TieneSIS { get; set; }
        public bool Gestante { get; set; }
        public int TotalAtenciones { get; set; }

        public Paciente() : base()
        {
            NumeroHistoriaClinica = "";
            Direccion = "";
            PostaAsignada = "";
        }

        public Paciente(string dni, string nombres, string apellidos, DateTime fechaNacimiento,
                        string telefono, string direccion, int idPostaAsignada)
            : base(dni, nombres, apellidos, fechaNacimiento, telefono)
        {
            NumeroHistoriaClinica = "";
            Direccion = direccion ?? "";
            IdPostaAsignada = idPostaAsignada;
            PostaAsignada = "";
        }

        /// <summary>Grupos de atención del negocio: niños, adolescentes, adultos y adultos mayores.</summary>
        public GrupoEtario ObtenerGrupoEtario()
        {
            int e = ObtenerEdad();
            if (e < 12) return GrupoEtario.Nino;
            if (e < 18) return GrupoEtario.Adolescente;
            if (e < 60) return GrupoEtario.Adulto;
            return GrupoEtario.AdultoMayor;
        }

        /// <summary>Adultos mayores, gestantes y menores de 5 años pasan a la cola prioritaria.</summary>
        public PrioridadCita CalcularPrioridad()
        {
            int e = ObtenerEdad();
            return (e >= 60 || e < 5 || Gestante) ? PrioridadCita.Prioritaria : PrioridadCita.Normal;
        }

        public void RegistrarAtencion(Cita c)
        {
            if (c == null) throw new ArgumentNullException("c");
            if (c.Paciente == null || c.Paciente.IdPaciente != IdPaciente)
                throw new InvalidOperationException("La cita no pertenece a este paciente.");
            c.MarcarAtendida();
            TotalAtenciones++;
        }

        public override string MostrarDatos()
        {
            return base.MostrarDatos() + " | HC: " + NumeroHistoriaClinica + " | Grupo: " + ObtenerGrupoEtario() + (TieneSIS ? " | SIS" : "");
        }

        public override string ToString() { return NombreCompleto + "  (" + NumeroHistoriaClinica + ")"; }
    }
}
