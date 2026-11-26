using System;
using System.Collections.Generic;

namespace SIGEPOSTA.Negocio
{
    public class Posta
    {
        public int IdPosta { get; set; }
        public string Nombre { get; set; }
        public string Direccion { get; set; }
        public string Distrito { get; set; }
        /// <summary>I-1, I-2 o I-3.</summary>
        public string Categoria { get; set; }
        public string Responsable { get; set; }
        public bool Activo { get; set; }
        public List<PersonalSalud> ListaPersonal { get; private set; }
        public List<Paciente> ListaPacientes { get; private set; }

        public Posta()
        {
            Nombre = ""; Direccion = ""; Distrito = ""; Categoria = "I-1"; Responsable = ""; Activo = true;
            ListaPersonal = new List<PersonalSalud>();
            ListaPacientes = new List<Paciente>();
        }

        public Posta(string nombre, string direccion, string distrito, string categoria, string responsable) : this()
        {
            Nombre = nombre; Direccion = direccion; Distrito = distrito; Categoria = categoria; Responsable = responsable;
        }

        public override string ToString() { return Nombre; }
    }
}
