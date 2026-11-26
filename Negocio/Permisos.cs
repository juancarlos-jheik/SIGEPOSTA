namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// RB-002 (Confidencialidad): el acceso a la información clínica es solo para personal autorizado.
    /// Matriz de permisos por rol, centralizada para que la interfaz y la lógica la consulten.
    /// </summary>
    public static class Permisos
    {
        public static bool GestionaPostas(RolUsuario r) { return r == RolUsuario.Administrador; }
        public static bool GestionaPersonal(RolUsuario r) { return r == RolUsuario.Administrador; }
        public static bool GestionaPacientes(RolUsuario r) { return true; }
        public static bool EditaPacientes(RolUsuario r) { return r != RolUsuario.Medico; }
        public static bool ProgramaCitas(RolUsuario r) { return r != RolUsuario.Medico; }
        public static bool RegistraLlegada(RolUsuario r) { return r != RolUsuario.Medico; }
        public static bool AtiendePacientes(RolUsuario r) { return r == RolUsuario.Medico || r == RolUsuario.Enfermera || r == RolUsuario.Obstetra; }
        /// <summary>Historia clínica / diagnósticos: solo el equipo asistencial (no admisión ni administración).</summary>
        public static bool VeDatosClinicos(RolUsuario r) { return AtiendePacientes(r); }
        public static bool VeInventario(RolUsuario r) { return r != RolUsuario.Admision; }
        public static bool EditaInventario(RolUsuario r) { return r == RolUsuario.Administrador || r == RolUsuario.Enfermera || r == RolUsuario.Obstetra; }
        public static bool VeReportes(RolUsuario r) { return true; }
        public static bool VeReportesClinicos(RolUsuario r) { return r != RolUsuario.Admision; }
        public static bool GestionaRespaldo(RolUsuario r) { return r == RolUsuario.Administrador; }
    }
}
