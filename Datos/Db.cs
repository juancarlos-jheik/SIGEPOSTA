using System;
using System.Data;
using System.Data.SqlClient;

namespace SIGEPOSTA.Datos
{
    /// <summary>
    /// Utilidades ADO.NET (Unidad 6): conexión, SqlCommand parametrizado, SqlDataAdapter/DataTable y transacciones.
    /// TODAS las consultas usan parámetros (nunca se concatenan datos del usuario) → previene inyección SQL.
    /// </summary>
    public static class Db
    {
        public static SqlConnection Abrir()
        {
            SqlConnection cn = new SqlConnection(Conexion.Cadena);
            cn.Open();
            return cn;
        }

        public static SqlParameter P(string nombre, object valor)
        {
            return new SqlParameter(nombre, valor ?? DBNull.Value);
        }

        /// <summary>Parámetro binario explícito (evita problemas de tipo con NULL).</summary>
        public static SqlParameter PBin(string nombre, byte[] valor)
        {
            SqlParameter p = new SqlParameter(nombre, SqlDbType.VarBinary, -1);
            p.Value = (object)valor ?? DBNull.Value;
            return p;
        }

        public static SqlCommand Cmd(string sql, SqlConnection cn, SqlTransaction tx, params SqlParameter[] ps)
        {
            SqlCommand cmd = new SqlCommand(sql, cn, tx);
            if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
            return cmd;
        }

        /// <summary>SqlDataAdapter → DataTable (para grillas y reportes).</summary>
        public static DataTable Tabla(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection cn = Abrir())
            using (SqlDataAdapter da = new SqlDataAdapter(sql, cn))
            {
                if (ps != null && ps.Length > 0) da.SelectCommand.Parameters.AddRange(ps);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        /// <summary>Ejecuta un procedimiento almacenado y devuelve el resultado como DataTable.</summary>
        public static DataTable Procedimiento(string nombre, params SqlParameter[] ps)
        {
            using (SqlConnection cn = Abrir())
            using (SqlDataAdapter da = new SqlDataAdapter(nombre, cn))
            {
                da.SelectCommand.CommandType = CommandType.StoredProcedure;
                if (ps != null && ps.Length > 0) da.SelectCommand.Parameters.AddRange(ps);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static int Ejecutar(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection cn = Abrir())
            using (SqlCommand cmd = Cmd(sql, cn, null, ps))
                return cmd.ExecuteNonQuery();
        }

        public static object Escalar(string sql, params SqlParameter[] ps)
        {
            using (SqlConnection cn = Abrir())
            using (SqlCommand cmd = Cmd(sql, cn, null, ps))
                return cmd.ExecuteScalar();
        }

        /// <summary>Ejecuta el trabajo dentro de una transacción: o se aplica todo (Commit) o nada (Rollback).</summary>
        public static void EnTransaccion(Action<SqlConnection, SqlTransaction> trabajo)
        {
            using (SqlConnection cn = Abrir())
            {
                SqlTransaction tx = cn.BeginTransaction();
                try
                {
                    trabajo(cn, tx);
                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch (Exception) { /* la conexión ya estaba caída */ }
                    throw;
                }
            }
        }

        public static string S(SqlDataReader r, string col)
        {
            object v = r[col];
            return v == DBNull.Value ? "" : Convert.ToString(v);
        }
    }

    /// <summary>Se lanza cuando se intenta registrar a una persona que ya existe (evita historias duplicadas).</summary>
    public class DuplicadoException : Exception
    {
        public DuplicadoException(string mensaje) : base(mensaje) { }
    }
}
