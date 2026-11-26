using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Datos
{
    public static class RepoPersonal
    {
        private const string SelPersonal =
            "SELECT ps.IdPersonal, ps.IdPosta, po.Nombre AS PostaNombre, ps.Cargo, ps.CodigoColegiatura, ps.EspecialidadOArea, ps.Activo, " +
            "       pe.IdPersona, pe.DniCifrado, pe.Nombres, pe.Apellidos, pe.FechaNacimiento, pe.Telefono, pe.Sexo " +
            "FROM PersonalSalud ps " +
            "JOIN Persona pe ON pe.IdPersona = ps.IdPersona " +
            "JOIN Posta po ON po.IdPosta = ps.IdPosta ";

        private static PersonalSalud Mapear(SqlDataReader r)
        {
            CargoPersonal cargo = (CargoPersonal)Enum.Parse(typeof(CargoPersonal), (string)r["Cargo"]);
            PersonalSalud p = PersonalSalud.Crear(cargo);
            p.IdPersonal = (int)r["IdPersonal"];
            p.IdPersona = (int)r["IdPersona"];
            p.IdPosta = (int)r["IdPosta"];
            p.PostaAsignada = (string)r["PostaNombre"];
            p.CodigoColegiatura = Db.S(r, "CodigoColegiatura");
            p.EspecialidadOArea = Db.S(r, "EspecialidadOArea");
            p.Activo = (bool)r["Activo"];
            try { p.Dni = ServicioCifrado.DescifrarTexto((byte[])r["DniCifrado"]); }
            catch (Exception) { }
            p.Nombres = (string)r["Nombres"];
            p.Apellidos = (string)r["Apellidos"];
            p.FechaNacimiento = (DateTime)r["FechaNacimiento"];
            p.Telefono = Db.S(r, "Telefono");
            p.Sexo = ((string)r["Sexo"]).Trim();
            return p;
        }

        /// <summary>idPosta = 0 devuelve el personal de toda la red.</summary>
        public static List<PersonalSalud> Listar(int idPosta, bool soloActivos)
        {
            List<PersonalSalud> lista = new List<PersonalSalud>();
            string where = " WHERE 1 = 1" + (idPosta > 0 ? " AND ps.IdPosta = @p" : "") + (soloActivos ? " AND ps.Activo = 1" : "");
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelPersonal + where + " ORDER BY pe.Apellidos, pe.Nombres", cn, null,
                       idPosta > 0 ? new SqlParameter[] { Db.P("@p", idPosta) } : new SqlParameter[0]))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        /// <summary>Profesionales que pueden atender citas (médicos, enfermeros y obstetras) de una posta.</summary>
        public static List<PersonalSalud> ListarAsistencial(int idPosta)
        {
            List<PersonalSalud> todos = Listar(idPosta, true);
            return todos.FindAll(delegate(PersonalSalud p)
            {
                return p.Cargo == CargoPersonal.Medico || p.Cargo == CargoPersonal.Enfermero || p.Cargo == CargoPersonal.Obstetra;
            });
        }

        public static void Insertar(PersonalSalud p)
        {
            if (p.IdPosta <= 0) throw new ArgumentException("Debe seleccionar la posta asignada.");
            if ((p.Cargo == CargoPersonal.Medico || p.Cargo == CargoPersonal.Enfermero || p.Cargo == CargoPersonal.Obstetra)
                && string.IsNullOrWhiteSpace(p.CodigoColegiatura))
                throw new ArgumentException("El código de colegiatura es obligatorio para personal asistencial.");
            string hash = ServicioCifrado.HashDni(p.Dni);
            Db.EnTransaccion(delegate(SqlConnection cn, SqlTransaction tx)
            {
                int idPersona;
                object existente = Db.Cmd("SELECT IdPersona FROM Persona WHERE DniHash=@h", cn, tx, Db.P("@h", hash)).ExecuteScalar();
                if (existente == null)
                {
                    idPersona = Convert.ToInt32(Db.Cmd(
                        "INSERT INTO Persona(DniCifrado, DniHash, Nombres, Apellidos, FechaNacimiento, Sexo, Telefono) " +
                        "VALUES(@dc, @dh, @n, @a, @f, @s, @t); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx,
                        Db.PBin("@dc", ServicioCifrado.CifrarTexto(p.Dni)), Db.P("@dh", hash), Db.P("@n", p.Nombres),
                        Db.P("@a", p.Apellidos), Db.P("@f", p.FechaNacimiento.Date), Db.P("@s", p.Sexo),
                        Db.P("@t", string.IsNullOrEmpty(p.Telefono) ? null : p.Telefono)).ExecuteScalar());
                }
                else
                {
                    idPersona = Convert.ToInt32(existente);
                    if (Db.Cmd("SELECT COUNT(*) FROM PersonalSalud WHERE IdPersona=@id", cn, tx, Db.P("@id", idPersona)).ExecuteScalar().ToString() != "0")
                        throw new DuplicadoException("Ya existe personal registrado con ese DNI.");
                }
                p.IdPersonal = Convert.ToInt32(Db.Cmd(
                    "INSERT INTO PersonalSalud(IdPersona, IdPosta, Cargo, CodigoColegiatura, EspecialidadOArea) " +
                    "VALUES(@ip, @po, @c, @cod, @e); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx,
                    Db.P("@ip", idPersona), Db.P("@po", p.IdPosta), Db.P("@c", p.Cargo.ToString()),
                    Db.P("@cod", p.CodigoColegiatura), Db.P("@e", p.EspecialidadOArea)).ExecuteScalar());
                p.IdPersona = idPersona;
            });
        }

        public static void Actualizar(PersonalSalud p)
        {
            Db.EnTransaccion(delegate(SqlConnection cn, SqlTransaction tx)
            {
                Db.Cmd("UPDATE Persona SET Nombres=@n, Apellidos=@a, FechaNacimiento=@f, Sexo=@s, Telefono=@t WHERE IdPersona=@id", cn, tx,
                    Db.P("@n", p.Nombres), Db.P("@a", p.Apellidos), Db.P("@f", p.FechaNacimiento.Date), Db.P("@s", p.Sexo),
                    Db.P("@t", string.IsNullOrEmpty(p.Telefono) ? null : p.Telefono), Db.P("@id", p.IdPersona)).ExecuteNonQuery();
                Db.Cmd("UPDATE PersonalSalud SET IdPosta=@po, CodigoColegiatura=@cod, EspecialidadOArea=@e WHERE IdPersonal=@id", cn, tx,
                    Db.P("@po", p.IdPosta), Db.P("@cod", p.CodigoColegiatura), Db.P("@e", p.EspecialidadOArea), Db.P("@id", p.IdPersonal)).ExecuteNonQuery();
            });
        }

        public static void CambiarEstado(int idPersonal, bool activo)
        {
            if (!activo)
            {
                int pend = Convert.ToInt32(Db.Escalar(
                    "SELECT COUNT(*) FROM Cita WHERE IdPersonal=@id AND Estado IN ('Programada','EnCola') AND Fecha >= @hoy",
                    Db.P("@id", idPersonal), Db.P("@hoy", DateTime.Today)));
                if (pend > 0) throw new InvalidOperationException("El profesional tiene " + pend + " cita(s) pendientes. Reprográmelas antes de darlo de baja.");
            }
            Db.Ejecutar("UPDATE PersonalSalud SET Activo=@a WHERE IdPersonal=@id", Db.P("@a", activo), Db.P("@id", idPersonal));
            if (!activo) Db.Ejecutar("UPDATE Usuario SET Activo = 0 WHERE IdPersonal=@id", Db.P("@id", idPersonal));
        }
    }
}
