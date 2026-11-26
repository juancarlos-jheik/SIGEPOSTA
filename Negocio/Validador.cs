using System;
using System.Text.RegularExpressions;

namespace SIGEPOSTA.Negocio
{
    /// <summary>Reglas de validación reutilizadas por el dominio y la interfaz (nunca se confía en la UI).</summary>
    public static class Validador
    {
        private static readonly Regex _dni = new Regex(@"^\d{8}$");
        private static readonly Regex _tel = new Regex(@"^\d{6,9}$");
        // RB-001 (Casos de uso de negocio): todo diagnóstico debe usar código CIE-10, p. ej. J06.9, A09, E11.9
        private static readonly Regex _cie = new Regex(@"^[A-Z]\d{2}(\.\d{1,2})?$");

        public static bool EsDniValido(string s) { return s != null && _dni.IsMatch(s); }
        public static bool EsTelefonoValido(string s) { return string.IsNullOrEmpty(s) || _tel.IsMatch(s); }
        public static bool EsCie10Valido(string s) { return s != null && _cie.IsMatch(s); }
        public static bool EsFechaNacimientoValida(DateTime f) { return f.Date <= DateTime.Today && f.Year >= 1900; }
    }
}
