using System.Security.Cryptography;

namespace InventarioMVC.Presentation.Services
{
    /// <summary>
    /// Usuarios de demostración para el login. Las contraseñas no se guardan en el repositorio:
    /// se leen de configuración (DemoUsers__Admin, DemoUsers__Manager, DemoUsers__User)
    /// o, si no se definen, se generan al arrancar y se muestran una vez en el log.
    /// </summary>
    public class DemoUserStore
    {
        private sealed record DemoUser(string Email, string Role, string SettingKey);

        private static readonly DemoUser[] Users =
        {
            new("admin@empresa.com", "Admin", "Admin"),
            new("manager@empresa.com", "Gerente", "Manager"),
            new("user@empresa.com", "Usuario", "User")
        };

        private readonly Dictionary<string, string> _passwords = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Carga las contraseñas desde configuración o genera las que falten.
        /// </summary>
        public DemoUserStore(IConfiguration configuration, ILogger<DemoUserStore> logger)
        {
            foreach (var user in Users)
            {
                var password = configuration[$"DemoUsers:{user.SettingKey}"];
                if (string.IsNullOrWhiteSpace(password))
                {
                    password = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
                    logger.LogWarning(
                        "DemoUsers__{Setting} no está definido. Contraseña generada para {Email}: {Password}",
                        user.SettingKey, user.Email, password);
                }

                _passwords[user.Email] = password;
            }
        }

        /// <summary>
        /// Indica si el email y la contraseña corresponden a un usuario de demostración.
        /// </summary>
        public bool ValidateCredentials(string email, string password) =>
            _passwords.TryGetValue(email, out var expected)
            && CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(expected),
                System.Text.Encoding.UTF8.GetBytes(password ?? string.Empty));

        /// <summary>
        /// Devuelve el rol del usuario de demostración.
        /// </summary>
        public string GetRole(string email) =>
            Users.FirstOrDefault(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase))?.Role ?? "Usuario";
    }
}
