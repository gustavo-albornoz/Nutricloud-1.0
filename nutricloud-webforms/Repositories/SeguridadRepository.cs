using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;

namespace nutricloud_webforms.Repositories
{
    public static class SeguridadRepository
    {
        private const int TamanioSalt = 16; // 128 bits
        private const int TamanioHash = 32; // 256 bits
        private const int Iteraciones = 100000;

        /// Hashea una contraseña con PBKDF2 y un salt aleatorio por usuario.
        /// Formato de salida: "{iteraciones}.{saltBase64}.{hashBase64}"
        public static string Encriptar(string password)
        {
            byte[] salt = new byte[TamanioSalt];

            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(salt);
            }

            byte[] hash = DerivarClave(password, salt, Iteraciones, TamanioHash);

            return string.Format("{0}.{1}.{2}", Iteraciones, Convert.ToBase64String(salt), Convert.ToBase64String(hash));
        }

        /// Verifica una contraseña en texto plano contra un hash almacenado. Soporta tanto el
        /// formato nuevo (PBKDF2 con salt) como el formato legado (SHA1 sin salt, usado antes de
        /// esta migración) para no invalidar las cuentas ya existentes.
        public static bool Verificar(string password, string hashAlmacenado)
        {
            if (string.IsNullOrEmpty(hashAlmacenado))
                return false;

            if (EsHashLegado(hashAlmacenado))
            {
                return EncriptarSha1Legado(password) == hashAlmacenado;
            }

            string[] partes = hashAlmacenado.Split('.');
            int iteraciones = int.Parse(partes[0]);
            byte[] salt = Convert.FromBase64String(partes[1]);
            byte[] hashEsperado = Convert.FromBase64String(partes[2]);

            byte[] hashCalculado = DerivarClave(password, salt, iteraciones, hashEsperado.Length);

            return SonIguales(hashCalculado, hashEsperado);
        }

        /// Los hashes legados (SHA1 sin salt) son un único token Base64, sin el separador "."
        /// que usa el formato nuevo.
        public static bool EsHashLegado(string hash)
        {
            return !string.IsNullOrEmpty(hash) && !hash.Contains(".");
        }

        private static byte[] DerivarClave(string password, byte[] salt, int iteraciones, int longitud)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iteraciones))
            {
                return pbkdf2.GetBytes(longitud);
            }
        }

        // Comparación en tiempo constante para no filtrar información por timing attack.
        private static bool SonIguales(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
                return false;

            int diferencia = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diferencia |= a[i] ^ b[i];
            }

            return diferencia == 0;
        }

        // Se mantiene únicamente para poder verificar contraseñas hasheadas antes de la migración a PBKDF2.
        private static string EncriptarSha1Legado(string originalPassword)
        {
            using (SHA1 sha1 = new SHA1CryptoServiceProvider())
            {
                byte[] inputBytes = (new UnicodeEncoding()).GetBytes(originalPassword);
                byte[] hash = sha1.ComputeHash(inputBytes);

                return Convert.ToBase64String(hash);
            }
        }
    }
}
