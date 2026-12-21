using System.Threading.Tasks;
using computerChip.Models;

namespace computerChip.Services.Interfaces
{
    public interface IAuthService
    {
        Task<(Usuarios Usuario, string AccessToken)?> LoginGoogleAsync(
            string googleSub,
            string email,
            string nombre,
            string? avatarUrl,
            string? refreshToken);

        Task<(Admin Admin, string AccessToken)?> AdminLoginAsync(
            string usuario,
            string password);
    }
}