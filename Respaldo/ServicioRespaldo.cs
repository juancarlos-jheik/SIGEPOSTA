using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Xml.Serialization;
using SIGEPOSTA.Negocio;
using SIGEPOSTA.Seguridad;

namespace SIGEPOSTA.Respaldo
{
    /// <summary>
    /// Respaldo y exportación (Unidad 3 + 4).
    /// Cadena del respaldo:  objeto → XML (XmlSerializer) → GZip (GZipStream) → AES (CryptoStream) → archivo .sigebak
    /// Se comprime ANTES de cifrar (un texto cifrado ya no se puede comprimir).
    /// </summary>
    public static class ServicioRespaldo
    {
        private static readonly byte[] Marca = new byte[] { (byte)'S', (byte)'G', (byte)'P', (byte)'1' };

        private static byte[] SerializarXml(RespaldoPosta r)
        {
            XmlSerializer serializer = new XmlSerializer(typeof(RespaldoPosta));
            using (MemoryStream ms = new MemoryStream())
            {
                serializer.Serialize(ms, r);
                return ms.ToArray();
            }
        }

        private static byte[] Comprimir(byte[] datos)
        {
            using (MemoryStream destino = new MemoryStream())
            {
                using (GZipStream gz = new GZipStream(destino, CompressionMode.Compress))
                {
                    gz.Write(datos, 0, datos.Length);
                }
                return destino.ToArray();
            }
        }

        private static byte[] Descomprimir(byte[] datos)
        {
            using (MemoryStream origen = new MemoryStream(datos))
            using (GZipStream gz = new GZipStream(origen, CompressionMode.Decompress))
            using (MemoryStream salida = new MemoryStream())
            {
                gz.CopyTo(salida);
                return salida.ToArray();
            }
        }

        public static long Guardar(RespaldoPosta respaldo, string ruta)
        {
            byte[] xml = SerializarXml(respaldo);
            byte[] gz = Comprimir(xml);
            byte[] cifrado = ServicioCifrado.CifrarBytes(gz);
            using (FileStream fs = new FileStream(ruta, FileMode.Create, FileAccess.Write))
            {
                fs.Write(Marca, 0, Marca.Length);
                fs.Write(cifrado, 0, cifrado.Length);
            }
            return new FileInfo(ruta).Length;
        }

        /// <summary>Respaldo de la historia clínica de un solo paciente.</summary>
        public static long ExportarHistoria(HistoriaClinica h, string ruta, string generadoPor)
        {
            RespaldoPosta r = new RespaldoPosta();
            r.Posta = h.Paciente != null ? h.Paciente.PostaAsignada : "";
            r.FechaGeneracion = DateTime.Now;
            r.GeneradoPor = generadoPor;
            r.Historias.Add(h);
            return Guardar(r, ruta);
        }

        /// <summary>Lee y verifica un respaldo (descifra, valida integridad, descomprime y deserializa).</summary>
        public static RespaldoPosta Abrir(string ruta)
        {
            byte[] todo = File.ReadAllBytes(ruta);
            if (todo.Length < 4 || todo[0] != Marca[0] || todo[1] != Marca[1] || todo[2] != Marca[2] || todo[3] != Marca[3])
                throw new InvalidDataException("El archivo no es un respaldo de SIGEPOSTA (.sigebak).");
            byte[] cifrado = new byte[todo.Length - 4];
            Buffer.BlockCopy(todo, 4, cifrado, 0, cifrado.Length);
            byte[] gz = ServicioCifrado.DescifrarBytes(cifrado);
            byte[] xml = Descomprimir(gz);
            XmlSerializer serializer = new XmlSerializer(typeof(RespaldoPosta));
            using (MemoryStream ms = new MemoryStream(xml))
            {
                return (RespaldoPosta)serializer.Deserialize(ms);
            }
        }

        /// <summary>Exporta un reporte (DataTable) como XML comprimido con GZip (.xml.gz), como en el enunciado.</summary>
        public static long ExportarTablaComprimida(DataTable tabla, string ruta)
        {
            tabla.TableName = "Reporte";
            using (FileStream destino = File.Create(ruta))
            using (GZipStream compresor = new GZipStream(destino, CompressionMode.Compress))
            {
                tabla.WriteXml(compresor, XmlWriteMode.WriteSchema);
            }
            return new FileInfo(ruta).Length;
        }
    }
}
