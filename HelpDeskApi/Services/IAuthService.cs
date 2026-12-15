using static HelpDeskApi.Dtos.AuthDtos;

namespace HelpDeskApi.Services  //controller <-> IAuthService <-> AuthService  
{
    public interface IAuthService //what methods should a class contains, but implementation given by AuthService.
    {
        Task<AuthResponseDto?> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto?> LoginAsync(LoginDto dto);
    }
}
