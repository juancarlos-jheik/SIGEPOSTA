namespace SIGEPOSTA.Negocio
{
    public enum EstadoCita { Programada, EnCola, EnAtencion, Atendida, Cancelada }
    public enum PrioridadCita { Normal = 0, Prioritaria = 1, Emergencia = 2 }
    public enum GrupoEtario { Nino, Adolescente, Adulto, AdultoMayor }
    public enum TipoMovimiento { Ingreso, Salida }
    public enum CargoPersonal { Medico, Enfermero, Obstetra, Tecnico, Administrativo }
    public enum RolUsuario { Administrador, Admision, Enfermera, Obstetra, Medico }
}
