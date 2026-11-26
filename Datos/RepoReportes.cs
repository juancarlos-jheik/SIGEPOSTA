using System;
using System.Data;
using SIGEPOSTA.Negocio;

namespace SIGEPOSTA.Datos
{
    public static class RepoReportes
    {
        /// <summary>Reporte: pacientes atendidos por posta (procedimiento almacenado).</summary>
        public static DataTable PacientesAtendidosPorPosta(DateTime desde, DateTime hasta)
        {
            return Db.Procedimiento("usp_PacientesAtendidosPorPosta", Db.P("@Desde", desde.Date), Db.P("@Hasta", hasta.Date));
        }

        /// <summary>Reporte: medicamentos con stock crítico o próximos a vencer (procedimiento almacenado). idPosta 0 = toda la red.</summary>
        public static DataTable StockCritico(int idPosta, int diasVencimiento)
        {
            return Db.Procedimiento("usp_MedicamentosStockCritico",
                Db.P("@IdPosta", idPosta > 0 ? (int?)idPosta : null), Db.P("@DiasVencimiento", diasVencimiento));
        }

        /// <summary>Reporte: citas del día (consulta parametrizada).</summary>
        public static DataTable CitasDelDia(int idPosta, DateTime fecha)
        {
            return RepoCitas.ListarTabla(idPosta, fecha);
        }
    }
}
