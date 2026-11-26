using System;
using System.Collections.Generic;
using System.Linq;

namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// Información operativa en memoria con colecciones genéricas (Unidad 2):
    /// List&lt;Paciente&gt;, List&lt;Cita&gt; y Dictionary&lt;posta, List&lt;Medicamento&gt;&gt;.
    /// Las búsquedas, filtros y ordenamientos se hacen con LINQ sobre estas colecciones.
    /// </summary>
    public class ContextoMemoria
    {
        public List<Paciente> PacientesRed = new List<Paciente>();
        public List<Cita> CitasDelDia = new List<Cita>();
        public Dictionary<int, List<Medicamento>> InventarioPorPosta = new Dictionary<int, List<Medicamento>>();

        /// <summary>Busca por DNI, N° de historia, nombres o apellidos; filtra por posta (0 = toda la red).</summary>
        public IEnumerable<Paciente> BuscarPacientes(string texto, int idPosta)
        {
            string t = (texto ?? "").Trim().ToUpperInvariant();
            IEnumerable<Paciente> q = PacientesRed;
            if (idPosta > 0) q = q.Where(p => p.IdPostaAsignada == idPosta);
            if (t.Length > 0)
                q = q.Where(p => p.Dni.Contains(t)
                              || p.NumeroHistoriaClinica.ToUpperInvariant().Contains(t)
                              || p.NombreCompleto.ToUpperInvariant().Contains(t));
            return q.OrderBy(p => p.Apellidos).ThenBy(p => p.Nombres);
        }

        public IEnumerable<Medicamento> MedicamentosEnAlerta(int idPosta, int dias)
        {
            List<Medicamento> lista;
            if (!InventarioPorPosta.TryGetValue(idPosta, out lista)) return new List<Medicamento>();
            return lista.Where(m => m.StockCritico || m.EstaVencido || m.PorVencer(dias))
                        .OrderBy(m => m.EstaVencido ? 0 : 1).ThenBy(m => m.StockActual);
        }

        /// <summary>Medicamentos con stock menor al mínimo permitido (requisito del módulo 2).</summary>
        public IEnumerable<Medicamento> MedicamentosStockMenorAlMinimo(int idPosta)
        {
            List<Medicamento> lista;
            if (!InventarioPorPosta.TryGetValue(idPosta, out lista)) return new List<Medicamento>();
            return lista.Where(m => m.StockActual < m.StockMinimo).OrderBy(m => m.StockActual);
        }
    }

    public static class Contexto
    {
        public static readonly ContextoMemoria Memoria = new ContextoMemoria();
    }
}
