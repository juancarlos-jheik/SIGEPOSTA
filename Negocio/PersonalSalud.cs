using System;

namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// Personal de salud (abstracta): Médico, Enfermero, Obstetra, Técnico y Administrativo.
    /// Cada tipo redefine Atender(): polimorfismo (BUC-001: la atención involucra a Enfermera/Obstetra/Médico).
    /// </summary>
    [Serializable]
    public abstract class PersonalSalud : Persona
    {
        public int IdPersonal { get; set; }
        public string CodigoColegiatura { get; set; }
        public int IdPosta { get; set; }
        public string PostaAsignada { get; set; }
        public bool Activo { get; set; }

        public abstract CargoPersonal Cargo { get; }
        /// <summary>Especialidad (médico) o área asignada (resto del personal).</summary>
        public abstract string EspecialidadOArea { get; set; }
        protected abstract string Titulo { get; }

        protected PersonalSalud() : base()
        {
            CodigoColegiatura = "";
            PostaAsignada = "";
            Activo = true;
        }

        protected PersonalSalud(string dni, string nombres, string apellidos, DateTime fechaNacimiento,
                                string telefono, string codigoColegiatura, int idPosta)
            : base(dni, nombres, apellidos, fechaNacimiento, telefono)
        {
            CodigoColegiatura = codigoColegiatura ?? "";
            IdPosta = idPosta;
            PostaAsignada = "";
            Activo = true;
        }

        public virtual string Atender(Paciente p)
        {
            return Titulo + " " + NombreCompleto + " atiende a " + p.NombreCompleto;
        }

        public override string MostrarDatos()
        {
            return base.MostrarDatos() + " | " + Cargo + " | " + EspecialidadOArea;
        }

        public override string ToString()
        {
            return NombreCompleto + " - " + Cargo + (string.IsNullOrEmpty(EspecialidadOArea) ? "" : " (" + EspecialidadOArea + ")");
        }

        /// <summary>Fábrica: crea la subclase correcta según el cargo.</summary>
        public static PersonalSalud Crear(CargoPersonal cargo)
        {
            switch (cargo)
            {
                case CargoPersonal.Medico: return new Medico();
                case CargoPersonal.Enfermero: return new Enfermero();
                case CargoPersonal.Obstetra: return new Obstetra();
                case CargoPersonal.Tecnico: return new TecnicoSalud();
                default: return new PersonalAdmision();
            }
        }
    }

    [Serializable]
    public class Medico : PersonalSalud
    {
        public string Especialidad { get; set; }
        public Medico() : base() { Especialidad = "Medicina General"; }
        public Medico(string dni, string nombres, string apellidos, DateTime fn, string tel, string cmp, int idPosta, string especialidad)
            : base(dni, nombres, apellidos, fn, tel, cmp, idPosta) { Especialidad = especialidad; }
        public override CargoPersonal Cargo { get { return CargoPersonal.Medico; } }
        public override string EspecialidadOArea { get { return Especialidad; } set { Especialidad = value; } }
        protected override string Titulo { get { return "Dr(a)."; } }
        public override string Atender(Paciente p)
        {
            return "Consulta médica (" + Especialidad + "): " + Titulo + " " + NombreCompleto +
                   " evalúa a " + p.NombreCompleto + ", emite diagnóstico CIE-10 y prescribe el tratamiento.";
        }
    }

    [Serializable]
    public class Enfermero : PersonalSalud
    {
        public string AreaAsignada { get; set; }
        public Enfermero() : base() { AreaAsignada = "Triaje"; }
        public Enfermero(string dni, string nombres, string apellidos, DateTime fn, string tel, string cep, int idPosta, string area)
            : base(dni, nombres, apellidos, fn, tel, cep, idPosta) { AreaAsignada = area; }
        public override CargoPersonal Cargo { get { return CargoPersonal.Enfermero; } }
        public override string EspecialidadOArea { get { return AreaAsignada; } set { AreaAsignada = value; } }
        protected override string Titulo { get { return "Lic."; } }
        public override string Atender(Paciente p)
        {
            return "Enfermería (" + AreaAsignada + "): " + Titulo + " " + NombreCompleto +
                   " realiza triaje, procedimientos y registro de " + p.NombreCompleto + ".";
        }
    }

    [Serializable]
    public class Obstetra : PersonalSalud
    {
        public string AreaAsignada { get; set; }
        public Obstetra() : base() { AreaAsignada = "Materno Infantil"; }
        public Obstetra(string dni, string nombres, string apellidos, DateTime fn, string tel, string cop, int idPosta, string area)
            : base(dni, nombres, apellidos, fn, tel, cop, idPosta) { AreaAsignada = area; }
        public override CargoPersonal Cargo { get { return CargoPersonal.Obstetra; } }
        public override string EspecialidadOArea { get { return AreaAsignada; } set { AreaAsignada = value; } }
        protected override string Titulo { get { return "Obst."; } }
        public override string Atender(Paciente p)
        {
            return "Atención materno infantil: " + Titulo + " " + NombreCompleto +
                   " controla a " + p.NombreCompleto + " (gestante/niño) según la norma técnica.";
        }
    }

    [Serializable]
    public class TecnicoSalud : PersonalSalud
    {
        public string Area { get; set; }
        public TecnicoSalud() : base() { Area = "Técnico en enfermería"; }
        public override CargoPersonal Cargo { get { return CargoPersonal.Tecnico; } }
        public override string EspecialidadOArea { get { return Area; } set { Area = value; } }
        protected override string Titulo { get { return "Téc."; } }
        public override string Atender(Paciente p)
        {
            return "Apoyo técnico: " + Titulo + " " + NombreCompleto + " asiste el procedimiento de " + p.NombreCompleto + ".";
        }
    }

    [Serializable]
    public class PersonalAdmision : PersonalSalud
    {
        public string Area { get; set; }
        public PersonalAdmision() : base() { Area = "Admisión"; }
        public override CargoPersonal Cargo { get { return CargoPersonal.Administrativo; } }
        public override string EspecialidadOArea { get { return Area; } set { Area = value; } }
        protected override string Titulo { get { return "Sr(a)."; } }
        public override string Atender(Paciente p)
        {
            return "Admisión: " + Titulo + " " + NombreCompleto + " registra el ingreso y los datos de " + p.NombreCompleto + ".";
        }
    }
}
