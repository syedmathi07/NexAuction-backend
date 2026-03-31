using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Persistence;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace NexAuction.Infrastructure.Identity
{
    public class TokenService :ITokenService
    {
        //public readonly UserRoles userRoles;
        public readonly IConfiguration Configuration;
        public readonly AppDbContext context;
        public readonly IPasswordHasher passwordHasher;
        public readonly RefreshToken refreshToken;
        public readonly Users user;
        public readonly Role role;

        public TokenService(IConfiguration configuration, AppDbContext context, IPasswordHasher passwordHasher/*, RefreshToken refreshToken, Users user, Role role*/)
        {
            //this.user = user;
            //this.role = role;
            this.Configuration = configuration;
            //this.userRoles = userRoles;
            this.context = context;
            this.passwordHasher = passwordHasher;
            //this.refreshToken = refreshToken;
        }

        public async Task<TokenResponseDto?> LoginAsync(Users users, string rolename)
        {
            //Users? users = await context.users.FirstOrDefaultAsync(u => u.Email == loginDTO.Email &&  !passwordHasher.VerifyPassword(loginDTO.Passwordlogin, u.Salt, u.PasswordHash));
            //if (users == null)
            //{
            //    return null;
            //}

            //if(logindto.loginreferestoken != refreshtoken.token)
            //{
                
            //}
            
            var token = new TokenResponseDto
            {
                AccessToken = CreateToken(users,rolename),
                Referesh_Token = await GenerateAndSaveRefreshToken(users,rolename)
            };
            return token;
            
        }
        public async Task<TokenResponseDto?> RefreshTokenAsync(string oldTokenString)
        {
            // 1. Join logic se Saved Token, User aur uska Role ek sath nikalen
            var data = await (from t in context.refreshTokens
                              join u in context.users on t.UID equals u.UID
                              join ur in context.usersRoles on u.UID equals ur.UID
                              join r in context.roles on ur.RId equals r.RId
                              where t.Token == oldTokenString && !t.IsRevokes
                              select new { TokenEntity = t, User = u, RoleName = r.Name })
                      .FirstOrDefaultAsync();

            // 2. Validation
            if (data == null || data.TokenEntity.Expirydate < DateTime.UtcNow)
            {
                return null; // Token invalid ya expire hai
            }

            // 3. Purane token ko revoke (khatam) karein
            data.TokenEntity.IsRevokes = true;
            context.refreshTokens.Update(data.TokenEntity);
            await context.SaveChangesAsync();

            // 4. Naya Access Token (JWT) aur Naya Refresh Token generate karein
            var newAccessToken =  CreateToken(data.User, data.RoleName);
            //var newRefreshTokenString = Guid.NewGuid().ToString(); // Simple unique string
            var newRefreshTokenString = await RefGenerateAndSaveRefreshToken(data.User);

            // 5. Naya Refresh Token DB mein save karein
            //var newTokenEntity = new RefreshToken
            //{
            //    Token = newRefreshTokenString,
            //    UID = data.User.UID,
            //    Expirydate = DateTime.UtcNow.AddDays(7),
            //    IsRevokes = false
            //};

            //await context.refreshTokens.AddAsync(newTokenEntity);
            //await context.SaveChangesAsync();

            // 6. Dono tokens wapis bhejen
            return new TokenResponseDto
            {
                AccessToken = newAccessToken,
                Referesh_Token = newRefreshTokenString.ToString()
            };

            //var user = await context.users.FindAsync(refreshToken.UID);
            //if (user == null)
            //{
            //    return null;
            //}
            //var token = new TokenResponseDto
            //{
            //    AccessToken = CreateToken(user,role),
            //    Referesh_Token = await GenerateAndSaveRefreshToken(user, refreshToken)
            //};

            //refreshToken.IsRevokes = true;
            //context.refreshTokens.Update(refreshToken);

            //var refreshtokenentity = new RefreshToken
            //{
            //    Token = token.Referesh_Token,
            //    UID = user.UID,
            //    Expirydate = DateTime.Now.AddDays(7),
            //    IsRevokes = false
            //};

            //await context.refreshTokens.AddAsync(refreshtokenentity);
            //await context.SaveChangesAsync();
            //return token;
        }


        private string CreateToken(Users users, string rolename)
        {
            var claim = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier,users.UID.ToString()),
                new Claim(ClaimTypes.Email,users.Email),
                new Claim(ClaimTypes.Role,rolename)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Configuration.GetValue<string>("AppSetting:Key")!));
            var cred = new SigningCredentials(key,SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: Configuration["AppSetting:Issuer"],
                audience: Configuration["AppSetting:Audience"],
                claims: claim,
                expires: DateTime.Now.AddHours(3),
                signingCredentials: cred
                );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private async Task<string> GenerateAndSaveRefreshToken(Users user,string rolename /*,RefreshToken refreshToken*/)
        {
            // 1. Random String Generate karein
            var randomnumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomnumber);
            var refreshtokenString = Convert.ToBase64String(randomnumber);

            // 2. Naya RefreshToken Entity object banayein (Yahan context mein save hoga)
            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshtokenString,
                UID = user.UID,
                Expirydate = DateTime.UtcNow.AddDays(7), // Expiry set karein
                IsRevokes = false
            };

            // 3. Database mein save karein
            await context.refreshTokens.AddAsync(refreshTokenEntity);
            await context.SaveChangesAsync();

            return refreshtokenString;
            //var randomnumber = new byte[32];
            //using var rng = RandomNumberGenerator.Create();
            //rng.GetBytes(randomnumber);
            //var refreshoken = Convert.ToBase64String(randomnumber);
            //refreshToken.Token = refreshoken;
            //refreshToken.Expirydate = DateTime.UtcNow.AddDays(1);
            //await context.SaveChangesAsync();
            //return refreshoken;
        }

        private async Task<string> RefGenerateAndSaveRefreshToken(Users user)
        {
            // 1. Random String Generate karein
            var randomnumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomnumber);
            var refreshtokenString = Convert.ToBase64String(randomnumber);

            // 2. Naya RefreshToken Entity object banayein (Yahan context mein save hoga)
            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshtokenString,
                UID = user.UID,
                Expirydate = DateTime.UtcNow.AddDays(7), // Expiry set karein
                IsRevokes = false
            };

            // 3. Database mein save karein
            await context.refreshTokens.AddAsync(refreshTokenEntity);
            await context.SaveChangesAsync();

            return refreshtokenString.ToString();
        }
            //public async Task<TokenResponseDto?> RegisterAsync(RegisterDTO registerDTO)
            //{ //register me refresh token aur jwt user ko denge 
            //    Users? users = await context.users.FirstOrDefaultAsync(u => u.Email == registerDTO.Email && !passwordHasher.VerifyPassword(registerDTO.Passwordregister, u.Salt, u.PasswordHash));
            //    if (users == null)
            //    {
            //        return null;
            //    }

            //    var token = new TokenResponseDto
            //    {
            //        AccessToken = CreateToken(user, role),
            //        Referesh_Token = await GenerateAndSaveRefreshToken(user, refreshToken)
            //    };
            //    var abc = new RefreshToken
            //    {
            //        Token = token.Referesh_Token,
            //        UID = users.UID,
            //        Expirydate = DateTime.UtcNow.AddDays(7),
            //        IsRevokes = false
            //    };
            //    return token;
            //}
    }
}
