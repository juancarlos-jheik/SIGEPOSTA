using System;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Datos
{
    /// <summary>
    /// Cadena de conexión (guardada en el almacenamiento aislado de cada PC/posta) y creación automática de la BD.
    /// Por defecto usa SQL Server LocalDB (viene con Visual Studio); puede cambiarse a SQL Server Express o a un servidor.
    /// </summary>
    public static class Conexion
    {
        private const string Archivo = "conexion.txt";
        public const string Predeterminada = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=SIGEPOSTA;Integrated Security=True;Connect Timeout=20";
        private static string _cadena;

        public static string Cadena
        {
            get
            {
                if (_cadena == null)
                {
                    string g = AlmacenAislado.LeerTexto(Archivo);
                    _cadena = string.IsNullOrWhiteSpace(g) ? Predeterminada : g.Trim();
                }
                return _cadena;
            }
        }

        /// <summary>Valida y guarda la cadena (siempre apuntando a la base SIGEPOSTA).</summary>
        public static void Guardar(string cadena)
        {
            SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(cadena);
            b.InitialCatalog = "SIGEPOSTA";
            _cadena = b.ConnectionString;
            AlmacenAislado.EscribirTexto(Archivo, _cadena);
        }

        public static bool Probar(string cadena, out string error)
        {
            try
            {
                SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(cadena);
                b.InitialCatalog = "master";
                using (SqlConnection cn = new SqlConnection(b.ConnectionString)) { cn.Open(); }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string LeerScript()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("SIGEPOSTA.sql"))
            {
                if (s != null)
                    using (StreamReader sr = new StreamReader(s, true)) return sr.ReadToEnd();
            }
            string ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"Database\SIGEPOSTA.sql");
            if (File.Exists(ruta)) return File.ReadAllText(ruta);
            throw new FileNotFoundException("No se encontró el script SIGEPOSTA.sql.");
        }

        /// <summary>Crea la base de datos, tablas, procedimientos y datos base si todavía no existen.</summary>
        public static void InicializarBaseDatos()
        {
            SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(Cadena);
            b.InitialCatalog = "master";
            using (SqlConnection cn = new SqlConnection(b.ConnectionString))
            {
                cn.Open();
                bool existe;
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT CASE WHEN DB_ID('SIGEPOSTA') IS NOT NULL AND OBJECT_ID('SIGEPOSTA.dbo.Cita','U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    existe = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                if (existe) return;

                string[] lotes = Regex.Split(LeerScript(), @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
                foreach (string lote in lotes)
                {
                    if (string.IsNullOrWhiteSpace(lote)) continue;
                    using (SqlCommand cmd = new SqlCommand(lote, cn))
                    {
                        cmd.CommandTimeout = 120;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            SqlConnection.ClearAllPools();
        }
    }
}
