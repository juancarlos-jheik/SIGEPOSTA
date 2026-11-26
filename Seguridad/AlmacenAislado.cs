using System;
using System.IO;
using System.IO.IsolatedStorage;
using System.Text;

namespace SIGEPOSTA.Seguridad
{
    /// <summary>
    /// Almacenamiento aislado (Unidad 4): guarda la llave maestra y la configuración local de cada posta
    /// en el IsolatedStorage del usuario de Windows, no en la carpeta de la aplicación.
    /// Si el almacenamiento aislado no está disponible, cae a una carpeta del perfil del usuario.
    /// </summary>
    public static class AlmacenAislado
    {
        private static string CarpetaRespaldo
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SIGEPOSTA");
                if (!Directory.Exists(d)) Directory.CreateDirectory(d);
                return d;
            }
        }

        public static string Descripcion { get; private set; }

        public static byte[] LeerBytes(string nombre)
        {
            try
            {
                using (IsolatedStorageFile almacen = IsolatedStorageFile.GetUserStoreForAssembly())
                {
                    Descripcion = "Almacenamiento aislado (IsolatedStorage) del usuario de Windows";
                    if (!almacen.FileExists(nombre)) return null;
                    using (IsolatedStorageFileStream fs = new IsolatedStorageFileStream(nombre, FileMode.Open, FileAccess.Read, almacen))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        fs.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
            }
            catch (Exception)
            {
                Descripcion = "Carpeta protegida del perfil del usuario (respaldo del almacenamiento aislado)";
                string ruta = Path.Combine(CarpetaRespaldo, nombre);
                return File.Exists(ruta) ? File.ReadAllBytes(ruta) : null;
            }
        }

        public static void EscribirBytes(string nombre, byte[] datos)
        {
            try
            {
                using (IsolatedStorageFile almacen = IsolatedStorageFile.GetUserStoreForAssembly())
                using (IsolatedStorageFileStream fs = new IsolatedStorageFileStream(nombre, FileMode.Create, FileAccess.Write, almacen))
                {
                    fs.Write(datos, 0, datos.Length);
                }
            }
            catch (Exception)
            {
                File.WriteAllBytes(Path.Combine(CarpetaRespaldo, nombre), datos);
            }
        }

        public static string LeerTexto(string nombre)
        {
            byte[] b = LeerBytes(nombre);
            return b == null ? null : Encoding.UTF8.GetString(b);
        }

        public static void EscribirTexto(string nombre, string texto)
        {
            EscribirBytes(nombre, Encoding.UTF8.GetBytes(texto));
        }
    }
}
