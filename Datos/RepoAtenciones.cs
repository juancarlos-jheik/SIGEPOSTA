using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Datos
{
    public static class RepoAtenciones
    {
        private const string SelAtencion =
            "SELECT a.IdAtencion, a.IdCita, a.IdPaciente, a.IdPersonal, a.IdPosta, a.FechaIngreso, a.FechaEgreso, a.DiagnosticoCifrado, " +
            "       a.TratamientoCifrado, a.NumeroFUA, a.EsEmergencia, a.Derivado, a.DestinoDerivacion, pe.Apellidos + N', ' + pe.Nombres AS Personal " +
            "FROM Atencion a JOIN PersonalSalud ps ON ps.IdPersonal = a.IdPersonal JOIN Persona pe ON pe.IdPersona = ps.IdPersona ";

        private static Atencion Mapear(SqlDataReader r)
        {
            Atencion a = new Atencion();
            a.IdAtencion = (int)r["IdAtencion"];
            a.IdCita = (int)r["IdCita"];
            a.IdPaciente = (int)r["IdPaciente"];
            a.IdPersonal = (int)r["IdPersonal"];
            a.IdPosta = (int)r["IdPosta"];
            a.NombrePersonal = (string)r["Personal"];
            a.FechaIngreso = (DateTime)r["FechaIngreso"];
            a.FechaEgreso = (DateTime)r["FechaEgreso"];
            a.DiagnosticoCifrado = Convert.ToBase64String((byte[])r["DiagnosticoCifrado"]);
            a.TratamientoCifrado = Convert.ToBase64String((byte[])r["TratamientoCifrado"]);
            a.NumeroFUA = Db.S(r, "NumeroFUA");
            a.EsEmergencia = (bool)r["EsEmergencia"];
            a.Derivado = (bool)r["Derivado"];
            a.DestinoDerivacion = Db.S(r, "DestinoDerivacion");
            return a;
        }

        public static List<Atencion> ListarPorPaciente(int idPaciente)
        {
            List<Atencion> lista = new List<Atencion>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelAtencion + "WHERE a.IdPaciente = @id ORDER BY a.FechaEgreso DESC", cn, null, Db.P("@id", idPaciente)))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read()) lista.Add(Mapear(r));
            return lista;
        }

        public static HistoriaClinica ObtenerHistoria(Paciente p)
        {
            HistoriaClinica h = new HistoriaClinica();
            h.NumeroHistoria = p.NumeroHistoriaClinica;
            h.Paciente = p;
            h.ListaAtenciones = ListarPorPaciente(p.IdPaciente);
            if (h.ListaAtenciones.Count > 0) h.DiagnosticoCifrado = h.ListaAtenciones[0].DiagnosticoCifrado;
            return h;
        }

        /// <summary>Historias clínicas de todos los pacientes asignados a una posta (para el respaldo masivo).</summary>
        public static List<HistoriaClinica> HistoriasDePosta(int idPosta, Action<int, int> progreso)
        {
            List<Paciente> pacientes = RepoPacientes.Listar().Where(p => p.IdPostaAsignada == idPosta).ToList();
            Dictionary<int, List<Atencion>> porPaciente = new Dictionary<int, List<Atencion>>();
            using (SqlConnection cn = Db.Abrir())
            using (SqlCommand cmd = Db.Cmd(SelAtencion + "JOIN Paciente pa ON pa.IdPaciente = a.IdPaciente WHERE pa.IdPostaAsignada = @p ORDER BY a.FechaEgreso DESC", cn, null, Db.P("@p", idPosta)))
            using (SqlDataReader r = cmd.ExecuteReader())
                while (r.Read())
                {
                    Atencion a = Mapear(r);
                    List<Atencion> l;
                    if (!porPaciente.TryGetValue(a.IdPaciente, out l)) { l = new List<Atencion>(); porPaciente[a.IdPaciente] = l; }
                    l.Add(a);
                }

            List<HistoriaClinica> historias = new List<HistoriaClinica>();
            int i = 0;
            foreach (Paciente p in pacientes)
            {
                HistoriaClinica h = new HistoriaClinica();
                h.NumeroHistoria = p.NumeroHistoriaClinica;
                h.Paciente = p;
                List<Atencion> l;
                if (porPaciente.TryGetValue(p.IdPaciente, out l)) { h.ListaAtenciones = l; h.DiagnosticoCifrado = l[0].DiagnosticoCifrado; }
                historias.Add(h);
                i++;
                if (progreso != null) progreso(i, pacientes.Count);
            }
            return historias;
        }
    }
}
