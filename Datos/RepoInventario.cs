using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Datos
{
    public static class RepoInventario
    {
        private static Medicamento Mapear(SqlDataReader r)
        {
            Medicamento m = new Medicamento();
            m.IdMedicamento = (int)r["IdMedicamento"];
            m.IdPosta = (int)r["IdPosta"];
            m.Nombre = (string)r["Nombre"];
            m.Presentacion = Db.S(r, "Presentacion");
            m.StockActual = (int)r["StockActual"];
            m.StockMinimo = (int)r["StockMinimo"];
            m.FechaVencimiento = (DateTime)r["FechaVencimiento"];
            return m;
        }

        public static List<Medicamento> Listar(int idPosta)
        {
            List<Medicamento> lista = new List<Medicamento>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd("SELECT IdMedicamento, IdPosta, Nombre, Presentacion, StockActual, StockMinimo, FechaVencimiento " +
                                           "FROM Medicamento WHERE IdPosta = @p AND Activo = 1 ORDER BY Nombre, FechaVencimiento", cn, null, Db.P("@p", idPosta)))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        /// <summary>Carga el inventario de toda la red en Dictionary&lt;idPosta, List&lt;Medicamento&gt;&gt;.</summary>
        public static Dictionary<int, List<Medicamento>> CargarPorPosta()
        {
            List<Medicamento> todos = new List<Medicamento>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = new SqlCommand("SELECT IdMedicamento, IdPosta, Nombre, Presentacion, StockActual, StockMinimo, FechaVencimiento FROM Medicamento WHERE Activo = 1", cn))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) todos.Add(Mapear(r));
            return todos.GroupBy(m => m.IdPosta).ToDictionary(g => g.Key, g => g.ToList());
        }

        private static void Validar(Medicamento m)
        {
            if (string.IsNullOrWhiteSpace(m.Nombre)) throw new ArgumentException("El nombre del medicamento es obligatorio.");
            if (m.StockMinimo < 0) throw new ArgumentException("El stock mínimo no puede ser negativo.");
            if (m.StockActual < 0) throw new ArgumentException("El stock no puede ser negativo.");
        }

        public static void Insertar(Medicamento m, int idUsuario)
        {
            Validar(m);
            Db.EnTransaccion(delegate(SqlConnection cn, SqlTransaction tx)
            {
                m.IdMedicamento = Convert.ToInt32(Db.Cmd(
                    "INSERT INTO Medicamento(IdPosta, Nombre, Presentacion, StockActual, StockMinimo, FechaVencimiento) " +
                    "VALUES(@po, @n, @pr, @s, @min, @v); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx,
                    Db.P("@po", m.IdPosta), Db.P("@n", m.Nombre.Trim()), Db.P("@pr", m.Presentacion), Db.P("@s", m.StockActual),
                    Db.P("@min", m.StockMinimo), Db.P("@v", m.FechaVencimiento.Date)).ExecuteScalar());
                if (m.StockActual > 0)
                    Db.Cmd("INSERT INTO MovimientoInventario(IdMedicamento, Tipo, Cantidad, Fecha, Motivo, IdUsuario) VALUES(@m, 'Ingreso', @c, @f, @mo, @u)", cn, tx,
                        Db.P("@m", m.IdMedicamento), Db.P("@c", m.StockActual), Db.P("@f", DateTime.Now), Db.P("@mo", "Stock inicial"), Db.P("@u", idUsuario)).ExecuteNonQuery();
            });
        }

        public static void Actualizar(Medicamento m)
        {
            Validar(m);
            Db.Ejecutar("UPDATE Medicamento SET Nombre=@n, Presentacion=@pr, StockMinimo=@min, FechaVencimiento=@v WHERE IdMedicamento=@id",
                Db.P("@n", m.Nombre.Trim()), Db.P("@pr", m.Presentacion), Db.P("@min", m.StockMinimo), Db.P("@v", m.FechaVencimiento.Date), Db.P("@id", m.IdMedicamento));
        }

        /// <summary>Ingreso o salida manual (compra, donación, merma, vencimiento...). Stock y movimiento en una sola transacción.</summary>
        public static void RegistrarMovimiento(int idMedicamento, TipoMovimiento tipo, int cantidad, string motivo, int idUsuario)
        {
            if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor que cero.");
            Db.EnTransaccion(delegate(SqlConnection cn, SqlTransaction tx)
            {
                string sql = tipo == TipoMovimiento.Ingreso
                    ? "UPDATE Medicamento SET StockActual = StockActual + @c WHERE IdMedicamento=@id"
                    : "UPDATE Medicamento SET StockActual = StockActual - @c WHERE IdMedicamento=@id AND StockActual >= @c";
                if (Db.Cmd(sql, cn, tx, Db.P("@c", cantidad), Db.P("@id", idMedicamento)).ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("Stock insuficiente para registrar la salida.");
                Db.Cmd("INSERT INTO MovimientoInventario(IdMedicamento, Tipo, Cantidad, Fecha, Motivo, IdUsuario) VALUES(@m, @t, @c, @f, @mo, @u)", cn, tx,
                    Db.P("@m", idMedicamento), Db.P("@t", tipo.ToString()), Db.P("@c", cantidad), Db.P("@f", DateTime.Now),
                    Db.P("@mo", motivo), Db.P("@u", idUsuario)).ExecuteNonQuery();
            });
        }

        public static DataTable Movimientos(int idPosta)
        {
            return Db.Tabla(
                "SELECT TOP 200 mi.IdMovimiento AS Id, CONVERT(VARCHAR(16), mi.Fecha, 120) AS Fecha, m.Nombre AS Medicamento, mi.Tipo, mi.Cantidad, " +
                "       ISNULL(mi.Motivo, '') AS Motivo, ISNULL(u.NombreUsuario, '') AS Usuario " +
                "FROM MovimientoInventario mi JOIN Medicamento m ON m.IdMedicamento = mi.IdMedicamento " +
                "LEFT JOIN Usuario u ON u.IdUsuario = mi.IdUsuario WHERE m.IdPosta = @p ORDER BY mi.IdMovimiento DESC", Db.P("@p", idPosta));
        }
    }
}
