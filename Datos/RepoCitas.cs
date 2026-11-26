using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Datos
{
    public static class RepoCitas
    {
        private const string SelCita =
            "SELECT c.IdCita, c.IdPaciente, c.IdPersonal, c.IdPosta, c.Fecha, c.Hora, c.Consultorio, c.Estado, c.Prioridad, " +
            "       c.HoraLlegada, c.TriajeNotas, c.Motivo, " +
            "       pa.NumeroHistoria, pa.TieneSIS, pa.Gestante, pe.Nombres, pe.Apellidos, pe.FechaNacimiento, pe.Sexo, pe.Telefono, " +
            "       ps.Cargo, pp.Nombres AS PNombres, pp.Apellidos AS PApellidos " +
            "FROM Cita c " +
            "JOIN Paciente pa ON pa.IdPaciente = c.IdPaciente " +
            "JOIN Persona pe ON pe.IdPersona = pa.IdPersona " +
            "LEFT JOIN PersonalSalud ps ON ps.IdPersonal = c.IdPersonal " +
            "LEFT JOIN Persona pp ON pp.IdPersona = ps.IdPersona ";

        private static Cita Mapear(SqlDataReader r)
        {
            Cita c = new Cita();
            c.IdCita = (int)r["IdCita"];
            c.IdPosta = (int)r["IdPosta"];
            c.Fecha = (DateTime)r["Fecha"];
            c.Hora = (TimeSpan)r["Hora"];
            c.Consultorio = (string)r["Consultorio"];
            c.Estado = (EstadoCita)Enum.Parse(typeof(EstadoCita), (string)r["Estado"]);
            c.Prioridad = (PrioridadCita)(byte)r["Prioridad"];
            c.HoraLlegada = r["HoraLlegada"] == DBNull.Value ? (DateTime?)null : (DateTime)r["HoraLlegada"];
            c.TriajeNotas = Db.S(r, "TriajeNotas");
            c.Motivo = Db.S(r, "Motivo");

            Paciente p = new Paciente();
            p.IdPaciente = (int)r["IdPaciente"];
            p.NumeroHistoriaClinica = (string)r["NumeroHistoria"];
            p.TieneSIS = (bool)r["TieneSIS"];
            p.Gestante = (bool)r["Gestante"];
            p.Nombres = (string)r["Nombres"];
            p.Apellidos = (string)r["Apellidos"];
            p.FechaNacimiento = (DateTime)r["FechaNacimiento"];
            p.Sexo = ((string)r["Sexo"]).Trim();
            p.Telefono = Db.S(r, "Telefono");
            c.Paciente = p;

            if (r["IdPersonal"] != DBNull.Value)
            {
                PersonalSalud m = PersonalSalud.Crear((CargoPersonal)Enum.Parse(typeof(CargoPersonal), (string)r["Cargo"]));
                m.IdPersonal = (int)r["IdPersonal"];
                m.Nombres = (string)r["PNombres"];
                m.Apellidos = (string)r["PApellidos"];
                c.Medico = m;
            }
            return c;
        }

        public static List<Cita> ListarDelDia(int idPosta, DateTime fecha)
        {
            List<Cita> lista = new List<Cita>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelCita + "WHERE c.IdPosta = @p AND c.Fecha = @f ORDER BY c.Hora", cn, null,
                       Db.P("@p", idPosta), Db.P("@f", fecha.Date)))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        public static Cita Obtener(int idCita)
        {
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelCita + "WHERE c.IdCita = @id", cn, null, Db.P("@id", idCita)))
            using (SqlDataReader r = cmd.ExecuteReader())
                return r.Read() ? Mapear(r) : null;
        }

        /// <summary>Citas de una fecha para la grilla (SqlDataAdapter → DataTable).</summary>
        public static DataTable ListarTabla(int idPosta, DateTime fecha)
        {
            return Db.Tabla(
                "SELECT c.IdCita AS Id, CONVERT(VARCHAR(5), c.Hora, 108) AS Hora, pe.Apellidos + N', ' + pe.Nombres AS Paciente, " +
                "       pa.NumeroHistoria AS HC, ISNULL(pp.Apellidos + N', ' + pp.Nombres, N'(por asignar)') AS Personal, " +
                "       c.Consultorio, c.Estado, CASE c.Prioridad WHEN 2 THEN 'Emergencia' WHEN 1 THEN 'Prioritaria' ELSE 'Normal' END AS Prioridad, c.Motivo " +
                "FROM Cita c JOIN Paciente pa ON pa.IdPaciente = c.IdPaciente JOIN Persona pe ON pe.IdPersona = pa.IdPersona " +
                "LEFT JOIN PersonalSalud ps ON ps.IdPersonal = c.IdPersonal LEFT JOIN Persona pp ON pp.IdPersona = ps.IdPersona " +
                "WHERE c.IdPosta = @p AND c.Fecha = @f ORDER BY c.Hora",
                Db.P("@p", idPosta), Db.P("@f", fecha.Date));
        }

        /// <summary>Horas ya ocupadas de un profesional en una fecha (para mostrar la disponibilidad).</summary>
        public static List<TimeSpan> HorasOcupadas(int idPersonal, DateTime fecha, int excluirIdCita)
        {
            List<TimeSpan> horas = new List<TimeSpan>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(
                "SELECT Hora FROM Cita WHERE IdPersonal = @p AND Fecha = @f AND Estado <> 'Cancelada' AND IdCita <> @x", cn, null,
                Db.P("@p", idPersonal), Db.P("@f", fecha.Date), Db.P("@x", excluirIdCita)))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) horas.Add((TimeSpan)r["Hora"]);
            return horas;
        }

        public static int Programar(Cita c)
        {
            object id = Db.Escalar(
                "INSERT INTO Cita(IdPaciente, IdPersonal, IdPosta, Fecha, Hora, Consultorio, Estado, Prioridad, Motivo) " +
                "VALUES(@pa, @ps, @po, @f, @h, @c, 'Programada', @pri, @m); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Db.P("@pa", c.Paciente.IdPaciente), Db.P("@ps", c.Medico == null ? (int?)null : c.Medico.IdPersonal),
                Db.P("@po", c.IdPosta), Db.P("@f", c.Fecha.Date), Db.P("@h", c.Hora), Db.P("@c", c.Consultorio),
                Db.P("@pri", (byte)c.Prioridad), Db.P("@m", c.Motivo));
            c.IdCita = Convert.ToInt32(id);
            return c.IdCita;
        }

        public static void ActualizarProgramacion(Cita c)
        {
            int n = Db.Ejecutar("UPDATE Cita SET Fecha=@f, Hora=@h, Consultorio=@c WHERE IdCita=@id AND Estado='Programada'",
                Db.P("@f", c.Fecha.Date), Db.P("@h", c.Hora), Db.P("@c", c.Consultorio), Db.P("@id", c.IdCita));
            if (n != 1) throw new InvalidOperationException("La cita ya no está en estado Programada.");
        }

        public static void Cancelar(int idCita)
        {
            int n = Db.Ejecutar("UPDATE Cita SET Estado='Cancelada' WHERE IdCita=@id AND Estado IN ('Programada','EnCola')", Db.P("@id", idCita));
            if (n != 1) throw new InvalidOperationException("Solo se pueden cancelar citas Programadas o en cola.");
        }

        public static void RegistrarLlegada(int idCita, PrioridadCita prioridad, string triaje)
        {
            int n = Db.Ejecutar(
                "UPDATE Cita SET Estado='EnCola', HoraLlegada=@ahora, Prioridad=CASE WHEN @pri > Prioridad THEN @pri ELSE Prioridad END, TriajeNotas=@t " +
                "WHERE IdCita=@id AND Estado='Programada' AND Fecha=@hoy",
                Db.P("@ahora", DateTime.Now), Db.P("@pri", (byte)prioridad), Db.P("@t", triaje), Db.P("@id", idCita), Db.P("@hoy", DateTime.Today));
            if (n != 1) throw new InvalidOperationException("La cita no es de hoy o ya registró su llegada.");
        }

        /// <summary>Atención de emergencia sin cita previa (flujo alternativo Alt-3a del BUC-001).</summary>
        public static int CrearEmergencia(int idPaciente, int idPosta, string consultorio, string motivo)
        {
            DateTime ahora = DateTime.Now;
            object id = Db.Escalar(
                "INSERT INTO Cita(IdPaciente, IdPersonal, IdPosta, Fecha, Hora, Consultorio, Estado, Prioridad, HoraLlegada, Motivo) " +
                "VALUES(@pa, NULL, @po, @f, @h, @c, 'EnCola', 2, @ll, @m); SELECT CAST(SCOPE_IDENTITY() AS INT);",
                Db.P("@pa", idPaciente), Db.P("@po", idPosta), Db.P("@f", ahora.Date),
                Db.P("@h", new TimeSpan(ahora.Hour, ahora.Minute, ahora.Second)), Db.P("@c", consultorio), Db.P("@ll", ahora), Db.P("@m", motivo));
            return Convert.ToInt32(id);
        }

        /// <summary>Toma al paciente de la cola (EnCola → EnAtencion). Devuelve false si otro profesional ya lo tomó.</summary>
        public static bool IniciarAtencion(int idCita)
        {
            return Db.Ejecutar("UPDATE Cita SET Estado='EnAtencion' WHERE IdCita=@id AND Estado='EnCola'", Db.P("@id", idCita)) == 1;
        }

        public static void LiberarAtencion(int idCita)
        {
            Db.Ejecutar("UPDATE Cita SET Estado='EnCola' WHERE IdCita=@id AND Estado='EnAtencion'", Db.P("@id", idCita));
        }

        /// <summary>
        /// REGISTRO TRANSACCIONAL DE UNA ATENCIÓN (módulo 6): en una sola operación atómica
        ///   1) marca la cita como Atendida, 2) inserta la atención (diagnóstico cifrado),
        ///   3) descuenta el stock de cada medicamento recetado, 4) registra el movimiento de inventario (Salida).
        /// Si cualquier paso falla (p. ej. stock insuficiente) se hace Rollback y no queda nada a medias.
        /// </summary>
        public static void RegistrarAtencion(Atencion a, List<ItemReceta> receta, int idUsuario)
        {
            using (SqlConnection cn = Db.Abrir())
            {
                SqlTransaction tx = cn.BeginTransaction();
                try
                {
                    // 1) Cita -> Atendida
                    SqlCommand cmd1 = new SqlCommand("UPDATE Cita SET Estado='Atendida' WHERE IdCita=@id AND Estado='EnAtencion'", cn, tx);
                    cmd1.Parameters.AddWithValue("@id", a.IdCita);
                    if (cmd1.ExecuteNonQuery() != 1)
                        throw new InvalidOperationException("La cita ya no está en atención (otro usuario pudo haberla modificado).");

                    // 2) Atención
                    SqlCommand cmdA = Db.Cmd(
                        "INSERT INTO Atencion(IdCita, IdPaciente, IdPersonal, IdPosta, FechaIngreso, FechaEgreso, DiagnosticoCifrado, TratamientoCifrado, " +
                        "NumeroFUA, EsEmergencia, Derivado, DestinoDerivacion) " +
                        "VALUES(@c, @pa, @ps, @po, @fi, @fe, @d, @t, @fua, @em, @de, @dd); SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx,
                        Db.P("@c", a.IdCita), Db.P("@pa", a.IdPaciente), Db.P("@ps", a.IdPersonal), Db.P("@po", a.IdPosta),
                        Db.P("@fi", a.FechaIngreso), Db.P("@fe", a.FechaEgreso),
                        Db.PBin("@d", Convert.FromBase64String(a.DiagnosticoCifrado)), Db.PBin("@t", Convert.FromBase64String(a.TratamientoCifrado)),
                        Db.P("@fua", string.IsNullOrEmpty(a.NumeroFUA) ? null : a.NumeroFUA), Db.P("@em", a.EsEmergencia),
                        Db.P("@de", a.Derivado), Db.P("@dd", string.IsNullOrEmpty(a.DestinoDerivacion) ? null : a.DestinoDerivacion));
                    a.IdAtencion = Convert.ToInt32(cmdA.ExecuteScalar());

                    // 3) y 4) Receta: stock y movimiento de inventario
                    foreach (ItemReceta item in receta)
                    {
                        SqlCommand cmd2 = new SqlCommand(
                            "UPDATE Medicamento SET StockActual = StockActual - @cant WHERE IdMedicamento=@id AND IdPosta=@po AND StockActual >= @cant", cn, tx);
                        cmd2.Parameters.AddWithValue("@cant", item.Cantidad);
                        cmd2.Parameters.AddWithValue("@id", item.IdMedicamento);
                        cmd2.Parameters.AddWithValue("@po", a.IdPosta);
                        if (cmd2.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("Stock insuficiente de \"" + item.Nombre + "\" para despachar " + item.Cantidad + " unidad(es).");

                        Db.Cmd("INSERT INTO MovimientoInventario(IdMedicamento, Tipo, Cantidad, Fecha, Motivo, IdAtencion, IdUsuario) " +
                               "VALUES(@m, 'Salida', @c, @f, @mo, @a, @u)", cn, tx,
                               Db.P("@m", item.IdMedicamento), Db.P("@c", item.Cantidad), Db.P("@f", DateTime.Now),
                               Db.P("@mo", "Receta - atención N° " + a.IdAtencion), Db.P("@a", a.IdAtencion), Db.P("@u", idUsuario)).ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch (Exception) { }
                    throw;
                }
            }
        }
    }
}
