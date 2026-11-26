using System;

namespace SIGEPOSTA.Negocio
{
    public class Medicamento
    {
        public int IdMedicamento { get; set; }
        public int IdPosta { get; set; }
        public string Nombre { get; set; }
        public string Presentacion { get; set; }
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public DateTime FechaVencimiento { get; set; }

        public Medicamento() { Nombre = ""; Presentacion = ""; FechaVencimiento = DateTime.Today.AddYears(1); StockMinimo = 10; }

        public int DiasParaVencer { get { return (int)(FechaVencimiento.Date - DateTime.Today).TotalDays; } }
        public bool EstaVencido { get { return FechaVencimiento.Date < DateTime.Today; } }
        public bool StockCritico { get { return StockActual < StockMinimo; } }
        public bool PorVencer(int dias) { return !EstaVencido && DiasParaVencer <= dias; }

        /// <summary>Texto de alerta con la misma prioridad que el procedimiento almacenado.</summary>
        public string Alerta(int dias)
        {
            if (EstaVencido) return "VENCIDO";
            if (StockActual == 0) return "AGOTADO";
            if (StockCritico) return "STOCK BAJO";
            if (PorVencer(dias)) return "POR VENCER";
            return "";
        }

        public override string ToString() { return Nombre + " " + Presentacion + "  (stock " + StockActual + ")"; }
    }

    public class MovimientoInventario
    {
        public int IdMovimiento { get; set; }
        public Medicamento Medicamento { get; set; }
        public TipoMovimiento Tipo { get; set; }
        public int Cantidad { get; set; }
        public DateTime Fecha { get; set; }
        public string Motivo { get; set; }
    }
}
