using System;
using System.Collections.Generic;

namespace SIGEPOSTA.Negocio
{
    /// <summary>
    /// Una atención clínica (BUC-001). Diagnóstico y tratamiento viajan SIEMPRE cifrados (Base64 del
    /// resultado AES); solo se descifran en pantalla para el personal autorizado.
    /// </summary>
    [Serializable]
    public class Atencion
    {
        public int IdAtencion { get; set; }
        public int IdCita { get; set; }
        public int IdPaciente { get; set; }
        public int IdPersonal { get; set; }
        public int IdPosta { get; set; }
        public string NombrePersonal { get; set; }
        /// <summary>Hora de ingreso a la posta (registro de llegada).</summary>
        public DateTime FechaIngreso { get; set; }
        /// <summary>Hora de egreso (fin de la atención).</summary>
        public DateTime FechaEgreso { get; set; }
        public string DiagnosticoCifrado { get; set; }
        public string TratamientoCifrado { get; set; }
        public string NumeroFUA { get; set; }
        public bool EsEmergencia { get; set; }
        public bool Derivado { get; set; }
        public string DestinoDerivacion { get; set; }

        public Atencion() { NombrePersonal = ""; DiagnosticoCifrado = ""; TratamientoCifrado = ""; NumeroFUA = ""; DestinoDerivacion = ""; }
    }

    /// <summary>Elemento de la receta: medicamento + cantidad, que descuenta stock en la misma transacción.</summary>
    public class ItemReceta
    {
        public int IdMedicamento { get; set; }
        public string Nombre { get; set; }
        public int Cantidad { get; set; }
    }

    /// <summary>Historia clínica electrónica ÚNICA del paciente (sirve también como raíz de serialización XML).</summary>
    [Serializable]
    public class HistoriaClinica
    {
        public string NumeroHistoria { get; set; }
        public Paciente Paciente { get; set; }
        public List<Atencion> ListaAtenciones { get; set; }
        /// <summary>Último diagnóstico (cifrado).</summary>
        public string DiagnosticoCifrado { get; set; }

        public HistoriaClinica() { NumeroHistoria = ""; ListaAtenciones = new List<Atencion>(); DiagnosticoCifrado = ""; }
    }

    /// <summary>Contenedor del respaldo de una posta (raíz del archivo .sigebak).</summary>
    [Serializable]
    public class RespaldoPosta
    {
        public string Posta { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public string GeneradoPor { get; set; }
        public List<HistoriaClinica> Historias { get; set; }
        public RespaldoPosta() { Posta = ""; GeneradoPor = ""; Historias = new List<HistoriaClinica>(); }
    }
}
