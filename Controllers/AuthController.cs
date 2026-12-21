
using AutoMapper;
using computerChip.DTOs.Requests.Admin;
using computerChip.DTOs.Responses.Auth;
using computerChip.Services.Interfaces;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace computerChip.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;

        public AuthController(
            IAuthService authService,
            IMapper mapper,
            IConfiguration configuration)
        {
            _authService = authService;
            _mapper = mapper;
            _configuration = configuration;
        }

        // ============================================
        // POST: api/auth/login-google
        // Login/Registro de USUARIOS con Google
        // ============================================
        [HttpPost("login-google")]
        public async Task<IActionResult> LoginGoogle(
            [FromBody] GoogleTokenRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.IdToken))
                return BadRequest(new { Error = "El token de Google es requerido" });

            try
            {
                var payload = await GoogleJsonWebSignature.ValidateAsync(
                    request.IdToken,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        Audience = new[]
                        {
                            _configuration["Authentication:Google:ClientId"]
                        }
                    });

                if (payload == null)
                    return Unauthorized(new { Error = "Token de Google inválido" });

                var googleSub = payload.Subject;
                var email = payload.Email;
                var nombre = payload.Name;
                var avatarUrl = payload.Picture;

                var result = await _authService.LoginGoogleAsync(
                    googleSub,
                    email,
                    nombre ?? "",
                    avatarUrl,
                    null);

                if (result == null)
                    return Unauthorized(new { Error = "Error al autenticar con Google" });

                var (usuario, accessToken) = result.Value;

                return Ok(new LoginResponse
                {
                    AccessToken = accessToken,
                    ExpiresIn = 3600,
                    Usuario = _mapper.Map<UsuarioLoginResponse>(usuario)
                });
            }
            catch (InvalidJwtException ex)
            {
                Console.WriteLine($"Token de Google inválido: {ex.Message}");
                return Unauthorized(new { Error = "Token de Google inválido" });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en login Google: {ex.Message}");
                return BadRequest(new { Error = ex.Message });
            }
        }

        // ============================================
        // POST: api/auth/admin/login
        // Login de ADMINISTRADOR con usuario + password
        // ============================================
        [HttpPost("admin/login")]
        public async Task<IActionResult> AdminLogin(
            [FromBody] AdminLoginRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.AdminLoginAsync(
                request.Usuario,
                request.Password);

            if (result == null)
                return Unauthorized(new { Error = "Credenciales inválidas" });

            var (admin, accessToken) = result.Value;

            return Ok(new AdminLoginResponse
            {
                AccessToken = accessToken,
                ExpiresIn = 3600,
                Admin = _mapper.Map<AdminResponse>(admin)
            });
        }

        // ============================================
        // GET: api/auth/me
        // Obtener datos del usuario autenticado
        // ============================================
        [HttpGet("me")]
        [Authorize]
        public IActionResult GetCurrentUser()
        {
            var usuarioIdClaim = User.FindFirst("usuarioId")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(usuarioIdClaim) ||
                !int.TryParse(usuarioIdClaim, out var usuarioId))
            {
                return Unauthorized(new
                {
                    Error = "No se pudo obtener el ID del usuario"
                });
            }

            return Ok(new
            {
                UsuarioId = usuarioId,
                Email = User.FindFirst(ClaimTypes.Email)?.Value,
                Nombre = User.FindFirst(ClaimTypes.Name)?.Value,
                Rol = User.FindFirst(ClaimTypes.Role)?.Value
            });
        }
    }

    // ============================================
    // REQUEST DTO
    // ============================================
    public class GoogleTokenRequest
    {
        public string IdToken { get; set; } = string.Empty;
    }
}
