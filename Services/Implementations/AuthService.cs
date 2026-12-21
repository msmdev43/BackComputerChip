using System.Threading.Tasks;
using computerChip.Models;
using computerChip.Services;
using computerChip.Services.Interfaces;

namespace computerChip.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IUsuarioService _usuarioService;
        private readonly IAdminService _adminService;
        private readonly ILoginGoogleService _loginGoogleService;
        private readonly JwtService _jwtService;

        public AuthService(
            IUsuarioService usuarioService,
            IAdminService adminService,
            ILoginGoogleService loginGoogleService,
            JwtService jwtService)
        {
            _usuarioService = usuarioService;
            _adminService = adminService;
            _loginGoogleService = loginGoogleService;
            _jwtService = jwtService;
        }

        // ============================================
        // LOGIN DE USUARIO CON GOOGLE
        // ============================================
        public async Task<(Usuarios Usuario, string AccessToken)?> LoginGoogleAsync(
            string googleSub,
            string email,
            string nombre,
            string? avatarUrl,
            string? refreshToken)
        {
            var loginGoogle = await _loginGoogleService.CreateOrUpdateGoogleLoginAsync(
                googleSub,
                email,
                nombre,
                avatarUrl,
                refreshToken
            );

            if (loginGoogle == null)
                return null;

            var usuario = loginGoogle.Usuarios;

            if (usuario == null && loginGoogle.usuarioId > 0)
            {
                usuario = await _usuarioService.GetByIdAsync(loginGoogle.usuarioId);
            }

            if (usuario == null)
                return null;

            var accessToken = _jwtService.GenerateToken(usuario);

            return (usuario, accessToken);
        }

        // ============================================
        // LOGIN DE ADMIN
        // ============================================
        public async Task<(Admin Admin, string AccessToken)?> AdminLoginAsync(
            string usuario,
            string password)
        {
            var admin = await _adminService.AuthenticateAsync(usuario, password);

            if (admin == null)
                return null;

            var accessToken = _jwtService.GenerateToken(admin.id, admin.usuario);

            return (admin, accessToken);
        }
    }
}