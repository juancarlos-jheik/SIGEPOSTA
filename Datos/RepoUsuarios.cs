using System;
using System.Data;
using System.Data.SqlClient;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Datos
{
    public static class RepoUsuarios
    {
        public static Usuario Autenticar(string nombre, string clave)
        {
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrEmpty(clave)) return null;
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(
                "SELECT u.IdUsuario, u.NombreUsuario, u.ClaveHash, u.Sal, u.Rol, u.IdPersonal, ps.IdPosta, pe.Nombres, pe.Apellidos " +
                "FROM Usuario u " +
                "LEFT JOIN PersonalSalud ps ON ps.IdPersonal = u.IdPersonal AND ps.Activo = 1 " +
                "LEFT JOIN Persona pe ON pe.IdPersona = ps.IdPersona " +
                "WHERE u.NombreUsuario = @u AND u.Activo = 1", cn, null, Db.P("@u", nombre.Trim())))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (!r.Read()) return null;
                if (!ServicioPassword.Verificar(clave, (byte[])r["Sal"], (byte[])r["ClaveHash"])) return null;
                Usuario u = new Usuario();
                u.IdUsuario = (int)r["IdUsuario"];
                u.NombreUsuario = (string)r["NombreUsuario"];
                u.Rol = (RolUsuario)Enum.Parse(typeof(RolUsuario), (string)r["Rol"]);
                if (r["IdPersonal"] != DBNull.Value)
                {
                    u.IdPersonal = (int)r["IdPersonal"];
                    if (r["IdPosta"] == DBNull.Value) return null;   // personal dado de baja
                    u.IdPosta = (int)r["IdPosta"];
                    u.NombreCompleto = (string)r["Apellidos"] + ", " + (string)r["Nombres"];
                }
                else u.NombreCompleto = "Administrador de la red";
                return u;
            }
        }

        public static bool Existe(string nombre)
        {
            return Convert.ToInt32(Db.Escalar("SELECT COUNT(*) FROM Usuario WHERE NombreUsuario=@u", Db.P("@u", nombre))) > 0;
        }

        public static void Crear(string nombre, string clave, RolUsuario rol, int? idPersonal)
        {
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length < 4) throw new ArgumentException("El usuario debe tener al menos 4 caracteres.");
            if (string.IsNullOrEmpty(clave) || clave.Length < 6) throw new ArgumentException("La contraseña debe tener al menos 6 caracteres.");
            if (Existe(nombre.Trim())) throw new DuplicadoException("Ya existe un usuario con ese nombre.");
            byte[] sal = ServicioPassword.NuevaSal();
            Db.Ejecutar("INSERT INTO Usuario(NombreUsuario, ClaveHash, Sal, Rol, IdPersonal) VALUES(@u, @h, @s, @r, @p)",
                Db.P("@u", nombre.Trim()), Db.PBin("@h", ServicioPassword.Hashear(clave, sal)), Db.PBin("@s", sal),
                Db.P("@r", rol.ToString()), Db.P("@p", idPersonal));
        }

        public static void CambiarClave(int idUsuario, string nueva)
        {
            if (string.IsNullOrEmpty(nueva) || nueva.Length < 6) throw new ArgumentException("La contraseña debe tener al menos 6 caracteres.");
            byte[] sal = ServicioPassword.NuevaSal();
            Db.Ejecutar("UPDATE Usuario SET ClaveHash=@h, Sal=@s WHERE IdUsuario=@id",
                Db.PBin("@h", ServicioPassword.Hashear(nueva, sal)), Db.PBin("@s", sal), Db.P("@id", idUsuario));
        }

        public static bool VerificarClave(int idUsuario, string clave)
        {
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd("SELECT ClaveHash, Sal FROM Usuario WHERE IdUsuario=@id", cn, null, Db.P("@id", idUsuario)))
            using (SqlDataReader r = cmd.ExecuteReader())
                return r.Read() && ServicioPassword.Verificar(clave, (byte[])r["Sal"], (byte[])r["ClaveHash"]);
        }

        public static DataTable ListarTabla()
        {
            return Db.Tabla(
                "SELECT u.IdUsuario AS Id, u.NombreUsuario AS Usuario, u.Rol, " +
                "ISNULL(pe.Apellidos + N', ' + pe.Nombres, N'(administrador)') AS Persona, CASE u.Activo WHEN 1 THEN 'Sí' ELSE 'No' END AS Activo " +
                "FROM Usuario u LEFT JOIN PersonalSalud ps ON ps.IdPersonal = u.IdPersonal LEFT JOIN Persona pe ON pe.IdPersona = ps.IdPersona ORDER BY u.NombreUsuario");
        }
    }

    /// <summary>RB-002: registro de quién accede a la información clínica.</summary>
    public static class Auditoria
    {
        public static void Registrar(string accion, string detalle)
        {
            try
            {
                string u = Sesion.Usuario == null ? null : Sesion.Usuario.NombreUsuario;
                Db.Ejecutar("INSERT INTO AuditoriaAcceso(Usuario, Accion, Detalle) VALUES(@u, @a, @d)",
                    Db.P("@u", u), Db.P("@a", accion), Db.P("@d", detalle));
            }
            catch (Exception) { /* la auditoría nunca debe impedir trabajar */ }
        }

        public static DataTable Listar()
        {
            return Db.Tabla("SELECT TOP 300 CONVERT(VARCHAR(19), Fecha, 120) AS Fecha, Usuario, Accion, Detalle FROM AuditoriaAcceso ORDER BY IdAuditoria DESC");
        }
    }
}
