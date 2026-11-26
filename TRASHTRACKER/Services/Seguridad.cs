using System.Security.Cryptography;

namespace TrashTracker.Services
{
    public static class Seguridad
    {
        private const int Iteraciones = 100_000;
        private const int TamanoSal = 16;
        private const int TamanoHash = 32;

        // Devuelve "sal:hash" en hexadecimal. Cada contraseña lleva su propia sal aleatoria.
        public static string CrearHash(string password)
        {
            byte[] sal = RandomNumberGenerator.GetBytes(TamanoSal);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
            return $"{Convert.ToHexString(sal)}:{Convert.ToHexString(hash)}";
        }

        public static bool Verificar(string password, string almacenado)
        {
            var partes = almacenado.Split(':');
            if (partes.Length != 2) return false;

            try
            {
                byte[] sal = Convert.FromHexString(partes[0]);
                byte[] esperado = Convert.FromHexString(partes[1]);
                byte[] calculado = Rfc2898DeriveBytes.Pbkdf2(password, sal, Iteraciones, HashAlgorithmName.SHA256, esperado.Length);
                return CryptographicOperations.FixedTimeEquals(calculado, esperado);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}