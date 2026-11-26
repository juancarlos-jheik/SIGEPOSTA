using System;

namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// Clase base ABSTRACTA de todas las personas del sistema (pacientes y personal de salud).
    /// Decisión de diseño: no tiene sentido crear una "Persona" genérica, por eso es abstracta;
    /// el polimorfismo se aplica en MostrarDatos() (virtual) y en Atender() de PersonalSalud.
    /// Encapsulamiento: atributos privados + propiedades públicas con validación en el set.
    /// </summary>
    [Serializable]
    public abstract class Persona
    {
        private string _dni = "00000000";
        private string _nombres = "";
        private string _apellidos = "";
        private string _telefono = "";
        private DateTime _fechaNacimiento = DateTime.Today;

        public int IdPersona { get; set; }

        public string Dni
        {
            get { return _dni; }
            set
            {
                if (!Validador.EsDniValido(value))
                    throw new ArgumentException("El DNI debe tener exactamente 8 dígitos numéricos.");
                _dni = value;
            }
        }

        public string Nombres
        {
            get { return _nombres; }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Los nombres son obligatorios.");
                _nombres = value.Trim();
            }
        }

        public string Apellidos
        {
            get { return _apellidos; }
            set
            {
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Los apellidos son obligatorios.");
                _apellidos = value.Trim();
            }
        }

        public DateTime FechaNacimiento
        {
            get { return _fechaNacimiento; }
            set
            {
                if (!Validador.EsFechaNacimientoValida(value))
                    throw new ArgumentException("La fecha de nacimiento no es válida.");
                _fechaNacimiento = value.Date;
            }
        }

        public string Telefono
        {
            get { return _telefono; }
            set
            {
                if (!Validador.EsTelefonoValido(value))
                    throw new ArgumentException("El teléfono debe tener entre 6 y 9 dígitos.");
                _telefono = value ?? "";
            }
        }

        /// <summary>"M" o "F".</summary>
        public string Sexo { get; set; }

        // Constructor por defecto (requerido también por XmlSerializer)
        protected Persona() { Sexo = "M"; }

        // Constructor parametrizado
        protected Persona(string dni, string nombres, string apellidos, DateTime fechaNacimiento, string telefono)
        {
            Dni = dni;
            Nombres = nombres;
            Apellidos = apellidos;
            FechaNacimiento = fechaNacimiento;
            Telefono = telefono;
            Sexo = "M";
        }

        public int ObtenerEdad()
        {
            DateTime hoy = DateTime.Today;
            int edad = hoy.Year - _fechaNacimiento.Year;
            if (_fechaNacimiento.Date > hoy.AddYears(-edad)) edad--;
            return edad;
        }

        public string NombreCompleto { get { return Apellidos + ", " + Nombres; } }

        /// <summary>El DNI se muestra enmascarado en listados (confidencialidad, RB-002).</summary>
        public string DniEnmascarado { get { return "****" + _dni.Substring(4); } }

        /// <summary>Método virtual: cada subclase lo redefine (polimorfismo).</summary>
        public virtual string MostrarDatos()
        {
            return string.Format("{0} | DNI: {1} | Edad: {2} años", NombreCompleto, DniEnmascarado, ObtenerEdad());
        }

        public override string ToString() { return NombreCompleto; }
    }
}
