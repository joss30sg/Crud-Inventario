using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using InventarioMVC.Presentation.Services;

namespace InventarioMVC.Presentation.Controllers
{
    /// <summary>
    /// Controlador de autenticación que gestiona el login y logout de usuarios.
    /// </summary>
    public class AuthController : Controller
    {
        private const string GuestEmail = "user@empresa.com";

        private readonly ILogger<AuthController> _logger;
        private readonly DemoUserStore _users;

        /// <summary>
        /// Constructor del controlador de autenticación.
        /// </summary>
        /// <param name="logger">Servicio de logging para registrar eventos de autenticación.</param>
        /// <param name="users">Usuarios de demostración con contraseñas definidas por configuración.</param>
        public AuthController(ILogger<AuthController> logger, DemoUserStore users)
        {
            _logger = logger;
            _users = users;
        }

        // El acceso de invitado facilita evaluar el proyecto: existe en desarrollo y en la demo pública
        // (Demo__EnableGuestLogin=true), nunca en un despliegue normal.
        private bool GuestLoginEnabled =>
            HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() ||
            HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue<bool>("Demo:EnableGuestLogin");

        /// <summary>
        /// Obtiene la página de login. Si el usuario ya está autenticado, lo redirige al inventario.
        /// </summary>
        /// <returns>Vista de login o redirección al inventario si ya está autenticado.</returns>
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "MovInventario");
            }

            ViewBag.GuestLoginEnabled = GuestLoginEnabled;
            return View();
        }

        /// <summary>
        /// Procesa el login del usuario. Valida las credenciales y crea una sesión autenticada.
        /// </summary>
        /// <param name="email">Email del usuario.</param>
        /// <param name="password">Contraseña del usuario.</param>
        /// <returns>Redirección al inventario si el login es exitoso, o vuelve a la vista de login si falla.</returns>
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (ValidarCredenciales(email, password))
            {
                await IniciarSesionAsync(email);
                _logger.LogInformation($"Usuario {email} inició sesión correctamente");
                return RedirectToAction("Index", "MovInventario");
            }

            _logger.LogWarning($"Intento de login fallido para usuario {email}");
            ViewBag.Error = "Email o contraseña incorrectos";
            ViewBag.GuestLoginEnabled = GuestLoginEnabled;
            return View();
        }

        /// <summary>
        /// Inicia sesión como el usuario de prueba sin contraseña (solo en desarrollo o en la demo pública).
        /// </summary>
        /// <returns>Redirección al inventario, o 404 si el acceso de invitado no está habilitado.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GuestLogin()
        {
            if (!GuestLoginEnabled)
            {
                return NotFound();
            }

            await IniciarSesionAsync(GuestEmail);
            _logger.LogInformation("Ingreso como invitado ({Email})", GuestEmail);
            return RedirectToAction("Index", "MovInventario");
        }

        private Task IniciarSesionAsync(string email)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.NameIdentifier, email),
                new Claim("NombreUsuario", ObtenerNombreUsuario(email)),
                new Claim(ClaimTypes.Role, ObtenerRol(email))
            };
            var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            };
            return HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);
        }

        /// <summary>
        /// Cierra la sesión del usuario autenticado y lo redirige a la página de login.
        /// </summary>
        /// <returns>Redirección a la página de login.</returns>
        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            _logger.LogInformation("Usuario cerró sesión");
            return RedirectToAction("Login", "Auth");
        }

        /// <summary>
        /// Muestra la página de acceso denegado cuando un usuario no tiene permisos.
        /// </summary>
        /// <returns>Vista de acceso denegado.</returns>
        public IActionResult AccessDenied()
        {
            return View();
        }

        private bool ValidarCredenciales(string email, string password) => _users.ValidateCredentials(email, password);

        private string ObtenerNombreUsuario(string email)
        {
            return email.Split('@')[0].ToUpper();
        }

        private string ObtenerRol(string email) => _users.GetRole(email);
    }
}
