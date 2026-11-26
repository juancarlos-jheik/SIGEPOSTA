using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace SIGEPOSTA.Seguridad
{
    /// <summary>
    /// Servicio de criptografía (Unidad 4).
    ///  - Cifrado simétrico AES-256-CBC con CryptoStream + IV aleatorio por dato.
    ///  - Cifrar-y-autenticar: se agrega HMAC-SHA256 (detecta alteración de los datos, "riesgo de alteración").
    ///  - DniHash: HMAC-SHA256 con llave secreta (permite buscar y evitar duplicados sin guardar el DNI en claro;
    ///    un hash simple del DNI se podría revertir probando los 10^8 números posibles).
    ///  - La llave maestra de 256 bits se genera una vez y se guarda en el almacenamiento aislado.
    ///
    /// Nota de diseño: el enunciado ejemplifica DES; se usa AES porque DES (56 bits) ya no es seguro.
    /// El mecanismo (SymmetricAlgorithm + CryptoStream) es el mismo que se explica en la Unidad 4.
    /// </summary>
    public static class ServicioCifrado
    {
        private const string ArchivoLlave = "master.key";
        private static byte[] _claveEnc, _claveMac, _claveIdx, _maestra;

        public static bool LlaveRecienCreada { get; private set; }
        /// <summary>Huella corta de la llave (para comprobar que dos equipos usan la misma).</summary>
        public static string Huella { get; private set; }

        public static void Inicializar()
        {
            byte[] maestra = AlmacenAislado.LeerBytes(ArchivoLlave);
            LlaveRecienCreada = false;
            if (maestra == null || maestra.Length != 32)
            {
                maestra = new byte[32];
                using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(maestra);
                AlmacenAislado.EscribirBytes(ArchivoLlave, maestra);
                LlaveRecienCreada = true;
            }
            Derivar(maestra);
        }

        private static void Derivar(byte[] maestra)
        {
            _maestra = maestra;
            using (HMACSHA256 h = new HMACSHA256(maestra))
            {
                _claveEnc = h.ComputeHash(Encoding.UTF8.GetBytes("SIGEPOSTA-ENC"));
                _claveMac = h.ComputeHash(Encoding.UTF8.GetBytes("SIGEPOSTA-MAC"));
                _claveIdx = h.ComputeHash(Encoding.UTF8.GetBytes("SIGEPOSTA-IDX"));
            }
            using (SHA256 s = SHA256.Create())
            {
                byte[] h = s.ComputeHash(maestra);
                Huella = BitConverter.ToString(h, 0, 4).Replace("-", "") + "-" + BitConverter.ToString(h, 4, 4).Replace("-", "");
            }
        }

        // ------------------------------------------------------------- núcleo
        private static byte[] Proteger(byte[] datos, byte[] kEnc, byte[] kMac)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = kEnc;
                aes.GenerateIV();
                byte[] iv = aes.IV;
                byte[] cifrado;
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        cs.Write(datos, 0, datos.Length);
                    }
                    cifrado = ms.ToArray();
                }
                byte[] cuerpo = new byte[iv.Length + cifrado.Length];
                Buffer.BlockCopy(iv, 0, cuerpo, 0, iv.Length);
                Buffer.BlockCopy(cifrado, 0, cuerpo, iv.Length, cifrado.Length);
                byte[] mac;
                using (HMACSHA256 h = new HMACSHA256(kMac)) mac = h.ComputeHash(cuerpo);
                byte[] salida = new byte[cuerpo.Length + mac.Length];
                Buffer.BlockCopy(cuerpo, 0, salida, 0, cuerpo.Length);
                Buffer.BlockCopy(mac, 0, salida, cuerpo.Length, mac.Length);
                return salida;
            }
        }

        private static byte[] Desproteger(byte[] blob, byte[] kEnc, byte[] kMac)
        {
            if (blob == null || blob.Length < 16 + 16 + 32)
                throw new CryptographicException("Datos cifrados incompletos.");
            int largoCuerpo = blob.Length - 32;
            byte[] cuerpo = new byte[largoCuerpo];
            Buffer.BlockCopy(blob, 0, cuerpo, 0, largoCuerpo);
            byte[] macRecibido = new byte[32];
            Buffer.BlockCopy(blob, largoCuerpo, macRecibido, 0, 32);
            byte[] macCalculado;
            using (HMACSHA256 h = new HMACSHA256(kMac)) macCalculado = h.ComputeHash(cuerpo);

            int diff = 0; // comparación en tiempo constante
            for (int i = 0; i < 32; i++) diff |= macRecibido[i] ^ macCalculado[i];
            if (diff != 0)
                throw new CryptographicException("Los datos fueron alterados o se usó una llave distinta.");

            byte[] iv = new byte[16];
            Buffer.BlockCopy(cuerpo, 0, iv, 0, 16);
            using (Aes aes = Aes.Create())
            {
                aes.Key = kEnc;
                aes.IV = iv;
                using (MemoryStream ms = new MemoryStream(cuerpo, 16, cuerpo.Length - 16))
                using (CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (MemoryStream salida = new MemoryStream())
                {
                    cs.CopyTo(salida);
                    return salida.ToArray();
                }
            }
        }

        // -------------------------------------------------------- API pública
        public static byte[] CifrarBytes(byte[] datos) { return Proteger(datos, _claveEnc, _claveMac); }
        public static byte[] DescifrarBytes(byte[] datos) { return Desproteger(datos, _claveEnc, _claveMac); }
        public static byte[] CifrarTexto(string texto) { return CifrarBytes(Encoding.UTF8.GetBytes(texto ?? "")); }
        public static string DescifrarTexto(byte[] datos) { return Encoding.UTF8.GetString(DescifrarBytes(datos)); }
        public static string CifrarBase64(string texto) { return Convert.ToBase64String(CifrarTexto(texto)); }

        public static string DescifrarBase64(string base64)
        {
            if (string.IsNullOrEmpty(base64)) return "";
            try { return DescifrarTexto(Convert.FromBase64String(base64)); }
            catch (Exception) { return "[no se pudo descifrar: llave distinta o dato alterado]"; }
        }

        public static string HashDni(string dni)
        {
            using (HMACSHA256 h = new HMACSHA256(_claveIdx))
            {
                byte[] r = h.ComputeHash(Encoding.UTF8.GetBytes(dni));
                StringBuilder sb = new StringBuilder(64);
                foreach (byte b in r) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // ------------------------------------- exportar / importar la llave
        // Permite que todas las PC de la red de postas compartan la misma llave.
        private static void DerivarDeFrase(string frase, byte[] sal, out byte[] kEnc, out byte[] kMac)
        {
            using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(frase, sal, 20000))
            {
                kEnc = d.GetBytes(32);
                kMac = d.GetBytes(32);
            }
        }

        public static void ExportarLlave(string ruta, string frase)
        {
            if (string.IsNullOrEmpty(frase) || frase.Length < 8) throw new ArgumentException("La frase de protección debe tener al menos 8 caracteres.");
            byte[] sal = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(sal);
            byte[] kEnc, kMac;
            DerivarDeFrase(frase, sal, out kEnc, out kMac);
            byte[] blob = Proteger(_maestra, kEnc, kMac);
            byte[] archivo = new byte[sal.Length + blob.Length];
            Buffer.BlockCopy(sal, 0, archivo, 0, sal.Length);
            Buffer.BlockCopy(blob, 0, archivo, sal.Length, blob.Length);
            File.WriteAllBytes(ruta, archivo);
        }

        public static void ImportarLlave(string ruta, string frase)
        {
            byte[] archivo = File.ReadAllBytes(ruta);
            if (archivo.Length < 16 + 64) throw new InvalidDataException("El archivo de llave no es válido.");
            byte[] sal = new byte[16];
            Buffer.BlockCopy(archivo, 0, sal, 0, 16);
            byte[] blob = new byte[archivo.Length - 16];
            Buffer.BlockCopy(archivo, 16, blob, 0, blob.Length);
            byte[] kEnc, kMac;
            DerivarDeFrase(frase, sal, out kEnc, out kMac);
            byte[] maestra;
            try { maestra = Desproteger(blob, kEnc, kMac); }
            catch (CryptographicException) { throw new CryptographicException("Frase incorrecta o archivo de llave dañado."); }
            if (maestra.Length != 32) throw new InvalidDataException("El archivo de llave no es válido.");
            AlmacenAislado.EscribirBytes(ArchivoLlave, maestra);
            Derivar(maestra);
            LlaveRecienCreada = false;
        }
    }

    /// <summary>Contraseñas de usuario: PBKDF2 (Rfc2898DeriveBytes, 10 000 iteraciones) con sal aleatoria.</summary>
    public static class ServicioPassword
    {
        public static byte[] NuevaSal()
        {
            byte[] sal = new byte[16];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(sal);
            return sal;
        }

        public static byte[] Hashear(string clave, byte[] sal)
        {
            using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(clave, sal, 10000)) return d.GetBytes(32);
        }

        public static bool Verificar(string clave, byte[] sal, byte[] hashGuardado)
        {
            byte[] h = Hashear(clave, sal);
            if (hashGuardado == null || hashGuardado.Length != h.Length) return false;
            int diff = 0;
            for (int i = 0; i < h.Length; i++) diff |= h[i] ^ hashGuardado[i];
            return diff == 0;
        }
    }
}
