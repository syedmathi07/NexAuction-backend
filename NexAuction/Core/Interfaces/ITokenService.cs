using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;

namespace NexAuction.Core.Interfaces
{
    public interface ITokenService
    {
        //string GenerateJwtToken(Users users, Role roles);
        //Task<TokenResponseDto?> string GenerateRefreshToken(RefreshToken refreshToken);


        Task<TokenResponseDto?> RefreshTokenAsync(string oldTokenString);
        Task<TokenResponseDto?> LoginAsync(Users users, string rolename);
        //Task<TokenResponseDto?> RegisterAsync(RegisterDTO registerDTO);
    }
}
