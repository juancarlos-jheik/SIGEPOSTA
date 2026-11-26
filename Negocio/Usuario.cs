namespace SIGEPOSTA.Negocio
{
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string NombreUsuario { get; set; }
        public RolUsuario Rol { get; set; }
        public int? IdPersonal { get; set; }
        /// <summary>Posta del personal (null para el administrador de la red).</summary>
        public int? IdPosta { get; set; }
        public string NombreCompleto { get; set; }
    }

    /// <summary>Sesión actual de la aplicación.</summary>
    public static class Sesion
    {
        public static Usuario Usuario { get; private set; }
        public static Posta Posta { get; private set; }
        public static RolUsuario Rol { get { return Usuario.Rol; } }

        public static void Iniciar(Usuario u, Posta p) { Usuario = u; Posta = p; }
        public static void Cerrar() { Usuario = null; Posta = null; }
    }
}
