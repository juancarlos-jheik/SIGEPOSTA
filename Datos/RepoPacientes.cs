using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Datos
{
    /// <summary>
    /// Pacientes. El DNI se guarda cifrado (DniCifrado) y se busca por su hash (DniHash): así una persona
    /// no puede tener dos historias clínicas aunque se atienda en distintas postas.
    /// </summary>
    public static class RepoPacientes
    {
        private const string SelPaciente =
            "SELECT pa.IdPaciente, pa.NumeroHistoria, pa.Direccion, pa.IdPostaAsignada, po.Nombre AS PostaNombre, pa.TieneSIS, pa.Gestante, " +
            "       pe.IdPersona, pe.DniCifrado, pe.Nombres, pe.Apellidos, pe.FechaNacimiento, pe.Telefono, pe.Sexo, " +
            "       (SELECT COUNT(*) FROM Atencion a WHERE a.IdPaciente = pa.IdPaciente) AS TotalAtenciones " +
            "FROM Paciente pa " +
            "JOIN Persona pe ON pe.IdPersona = pa.IdPersona " +
            "JOIN Posta po ON po.IdPosta = pa.IdPostaAsignada ";

        private static Paciente Mapear(SqlDataReader r)
        {
            Paciente p = new Paciente();
            p.IdPaciente = (int)r["IdPaciente"];
            p.IdPersona = (int)r["IdPersona"];
            p.NumeroHistoriaClinica = (string)r["NumeroHistoria"];
            p.Direccion = Db.S(r, "Direccion");
            p.IdPostaAsignada = (int)r["IdPostaAsignada"];
            p.PostaAsignada = (string)r["PostaNombre"];
            p.TieneSIS = (bool)r["TieneSIS"];
            p.Gestante = (bool)r["Gestante"];
            p.TotalAtenciones = (int)r["TotalAtenciones"];
            try { p.Dni = ServicioCifrado.DescifrarTexto((byte[])r["DniCifrado"]); }
            catch (Exception) { /* llave distinta: el DNI queda en 00000000 y se avisa al iniciar sesión */ }
            p.Nombres = (string)r["Nombres"];
            p.Apellidos = (string)r["Apellidos"];
            p.FechaNacimiento = (DateTime)r["FechaNacimiento"];
            p.Telefono = Db.S(r, "Telefono");
            p.Sexo = ((string)r["Sexo"]).Trim();
            return p;
        }

        /// <summary>Carga todos los pacientes de la red en una colección List&lt;Paciente&gt; (Unidad 2).</summary>
        public static List<Paciente> Listar()
        {
            List<Paciente> lista = new List<Paciente>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = new SqlCommand(SelPaciente + "ORDER BY pe.Apellidos, pe.Nombres", cn))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        public static Paciente BuscarPorDni(string dni)
        {
            if (!Validador.EsDniValido(dni)) return null;
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelPaciente + "WHERE pe.DniHash = @h", cn, null, Db.P("@h", ServicioCifrado.HashDni(dni))))
            using (SqlDataReader r = cmd.ExecuteReader())
                return r.Read() ? Mapear(r) : null;
        }

        public static Paciente Obtener(int idPaciente)
        {
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelPaciente + "WHERE pa.IdPaciente = @id", cn, null, Db.P("@id", idPaciente)))
            using (SqlDataReader r = cmd.ExecuteReader())
                return r.Read() ? Mapear(r) : null;
        }

        private static void Validar(Paciente p)
        {
            if (p.IdPostaAsignada <= 0) throw new ArgumentException("Debe seleccionar la posta asignada.");
            if (p.Gestante && p.Sexo != "F") throw new ArgumentException("Solo una paciente de sexo femenino puede marcarse como gestante.");
        }

        public static void Insertar(Paciente p)
        {
            Validar(p);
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
                    object yaPaciente = Db.Cmd(
                        "SELECT pa.NumeroHistoria + ' (' + po.Nombre + ')' FROM Paciente pa JOIN Posta po ON po.IdPosta = pa.IdPostaAsignada WHERE pa.IdPersona=@id",
                        cn, tx, Db.P("@id", idPersona)).ExecuteScalar();
                    if (yaPaciente != null)
                        throw new DuplicadoException("Ya existe una historia clínica para este DNI: " + yaPaciente + ".");
                }
                p.IdPaciente = Convert.ToInt32(Db.Cmd(
                    "INSERT INTO Paciente(IdPersona, Direccion, IdPostaAsignada, TieneSIS, Gestante) " +
                    "VALUES(@ip, @d, @po, @sis, @g); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx,
                    Db.P("@ip", idPersona), Db.P("@d", p.Direccion), Db.P("@po", p.IdPostaAsignada),
                    Db.P("@sis", p.TieneSIS), Db.P("@g", p.Gestante)).ExecuteScalar());
                p.IdPersona = idPersona;
                p.NumeroHistoriaClinica = (string)Db.Cmd("SELECT NumeroHistoria FROM Paciente WHERE IdPaciente=@id", cn, tx, Db.P("@id", p.IdPaciente)).ExecuteScalar();
            });
        }

        /// <summary>Actualiza datos del paciente (incluye traslado de posta). El DNI no se modifica.</summary>
        public static void Actualizar(Paciente p)
        {
            Validar(p);
            Db.EnTransaccion(delegate(SqlConnection cn, SqlTransaction tx)
            {
                Db.Cmd("UPDATE Persona SET Nombres=@n, Apellidos=@a, FechaNacimiento=@f, Sexo=@s, Telefono=@t WHERE IdPersona=@id", cn, tx,
                    Db.P("@n", p.Nombres), Db.P("@a", p.Apellidos), Db.P("@f", p.FechaNacimiento.Date), Db.P("@s", p.Sexo),
                    Db.P("@t", string.IsNullOrEmpty(p.Telefono) ? null : p.Telefono), Db.P("@id", p.IdPersona)).ExecuteNonQuery();
                Db.Cmd("UPDATE Paciente SET Direccion=@d, IdPostaAsignada=@po, TieneSIS=@sis, Gestante=@g WHERE IdPaciente=@id", cn, tx,
                    Db.P("@d", p.Direccion), Db.P("@po", p.IdPostaAsignada), Db.P("@sis", p.TieneSIS), Db.P("@g", p.Gestante),
                    Db.P("@id", p.IdPaciente)).ExecuteNonQuery();
            });
        }
    }
}
