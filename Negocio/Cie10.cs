using System.Collections.Generic;
using System.Linq;

namespace SIGEPOSTA.Negocio
{
    /// <summary>Catálogo reducido de diagnósticos CIE-10 frecuentes en el primer nivel de atención (RB-001).</summary>
    public static class Cie10
    {
        public class Item
        {
            public string Codigo { get; set; }
            public string Descripcion { get; set; }
            public override string ToString() { return Codigo + " - " + Descripcion; }
        }

        private static readonly string[] _datos = new string[]
        {
            "J00|Rinofaringitis aguda (resfriado común)", "J02.9|Faringitis aguda no especificada",
            "J06.9|Infección aguda de las vías respiratorias superiores", "J18.9|Neumonía no especificada",
            "J20.9|Bronquitis aguda no especificada", "J45.9|Asma no especificada",
            "A09|Diarrea y gastroenteritis de presunto origen infeccioso", "B82.9|Parasitosis intestinal no especificada",
            "K29.7|Gastritis no especificada", "K21.9|Reflujo gastroesofágico", "N39.0|Infección de vías urinarias",
            "E11.9|Diabetes mellitus tipo 2 sin complicaciones", "I10|Hipertensión esencial (primaria)",
            "D50.9|Anemia por deficiencia de hierro", "E44.0|Desnutrición proteicocalórica moderada",
            "E66.9|Obesidad no especificada", "R50.9|Fiebre no especificada", "R51|Cefalea", "M54.5|Lumbago",
            "L08.9|Infección local de la piel", "T14.9|Traumatismo no especificado", "H10.9|Conjuntivitis no especificada",
            "Z00.1|Control de salud del niño (CRED)", "Z34.9|Supervisión de embarazo normal",
            "Z30.9|Atención para anticoncepción", "O80|Parto único espontáneo", "Z23|Inmunización (vacunación)"
        };

        public static readonly List<Item> Catalogo = _datos
            .Select(s => { string[] p = s.Split('|'); return new Item { Codigo = p[0], Descripcion = p[1] }; })
            .ToList();
    }
}
