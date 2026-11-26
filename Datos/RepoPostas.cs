using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Datos
{
    public static class RepoPostas
    {
        public static List<Posta> Listar(bool soloActivas)
        {
            List<Posta> lista = new List<Posta>();
            string sql = "SELECT IdPosta, Nombre, Direccion, Distrito, Categoria, Responsable, Activo FROM Posta "
                       + (soloActivas ? "WHERE Activo = 1 " : "") + "ORDER BY Nombre";
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = new SqlCommand(sql, cn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    Posta p = new Posta();
                    p.IdPosta = r.GetInt32(0);
                    p.Nombre = r.GetString(1);
                    p.Direccion = r.GetString(2);
                    p.Distrito = r.GetString(3);
                    p.Categoria = r.GetString(4).Trim();
                    p.Responsable = r.GetString(5);
                    p.Activo = r.GetBoolean(6);
                    lista.Add(p);
                }
            }
            return lista;
        }

        private static void Validar(Posta p)
        {
            if (string.IsNullOrWhiteSpace(p.Nombre)) throw new ArgumentException("El nombre de la posta es obligatorio.");
            if (string.IsNullOrWhiteSpace(p.Direccion)) throw new ArgumentException("La dirección es obligatoria.");
            if (string.IsNullOrWhiteSpace(p.Distrito)) throw new ArgumentException("El distrito es obligatorio.");
            if (p.Categoria != "I-1" && p.Categoria != "I-2" && p.Categoria != "I-3") throw new ArgumentException("La categoría debe ser I-1, I-2 o I-3.");
            if (string.IsNullOrWhiteSpace(p.Responsable)) throw new ArgumentException("El responsable es obligatorio.");
        }

        public static int Insertar(Posta p)
        {
            Validar(p);
            object id = Db.Escalar(
                "INSERT INTO Posta(Nombre, Direccion, Distrito, Categoria, Responsable) VALUES(@n, @d, @di, @c, @r); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Db.P("@n", p.Nombre.Trim()), Db.P("@d", p.Direccion.Trim()), Db.P("@di", p.Distrito.Trim()),
                Db.P("@c", p.Categoria), Db.P("@r", p.Responsable.Trim()));
            return Convert.ToInt32(id);
        }

        public static void Actualizar(Posta p)
        {
            Validar(p);
            Db.Ejecutar("UPDATE Posta SET Nombre=@n, Direccion=@d, Distrito=@di, Categoria=@c, Responsable=@r WHERE IdPosta=@id",
                Db.P("@n", p.Nombre.Trim()), Db.P("@d", p.Direccion.Trim()), Db.P("@di", p.Distrito.Trim()),
                Db.P("@c", p.Categoria), Db.P("@r", p.Responsable.Trim()), Db.P("@id", p.IdPosta));
        }

        public static void DarDeBaja(int idPosta)
        {
            int pendientes = Convert.ToInt32(Db.Escalar(
                "SELECT COUNT(*) FROM Cita WHERE IdPosta=@id AND Estado IN ('Programada','EnCola','EnAtencion') AND Fecha >= @hoy",
                Db.P("@id", idPosta), Db.P("@hoy", DateTime.Today)));
            if (pendientes > 0)
                throw new InvalidOperationException("La posta tiene " + pendientes + " cita(s) pendientes. Reprográmelas o cancélelas antes de darla de baja.");
            Db.Ejecutar("UPDATE Posta SET Activo = 0 WHERE IdPosta=@id", Db.P("@id", idPosta));
        }

        public static void Reactivar(int idPosta)
        {
            Db.Ejecutar("UPDATE Posta SET Activo = 1 WHERE IdPosta=@id", Db.P("@id", idPosta));
        }
    }
}
