using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexAuction.Core.DTO.Request;
using NexAuction.Core.Entites;
using NexAuction.Core.Interfaces;
using NexAuction.Infrastructure.Identity;
using NexAuction.Infrastructure.Logging;
using NexAuction.Infrastructure.Persistence;
using System.Security.Claims;

namespace NexAuction.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        public readonly AppDbContext Context;
        public readonly IPasswordHasher passwordHasher;
        public readonly ITokenService tokenService;

        public AuthController(AppDbContext Context, IPasswordHasher passwordHasher, ITokenService tokenService)
        {
            this.Context = Context;
            this.passwordHasher = passwordHasher;
            this.tokenService = tokenService;
        }

        [HttpPost("Register")]
        public async Task<ActionResult<TokenResponseDto>> RegisterUser(RegisterDTO registerDTO)
        {
            if (await Context.users.AnyAsync(u => u.Email == registerDTO.Email))
            {
                return BadRequest("user already exist");
            }
            var passResult = passwordHasher.HashPassword(registerDTO.Passwordregister);
            var user = new Users
            {
                FullName = registerDTO.FullName,
                Email = registerDTO.Email,
                PasswordHash = passResult.Hash,
                Salt = passResult.Salt,
                Provider = "local",
                CreatedAt = DateTime.UtcNow

            };
            await Context.users.AddAsync(user);
            await Context.SaveChangesAsync();

            //har user ko bydefault buyer kia he,  Code mein default "Buyer" rakhein. :
            //var rolename = string.IsNullOrEmpty(registerDTO.RegisterRole) ? "Buyer" : registerDTO.RegisterRole;
            //var role = await Context.roles.FirstOrDefaultAsync(u => u.Name == rolename);

            //if (role != null)
            //{
            //    var userRole = new UserRoles
            //    {
            //        UID = user.UID,
            //        RId = role.RId
            //    };
            //    await Context.usersRoles.AddAsync(userRole);
            //    await Context.SaveChangesAsync();
            //}
            var roles = new Role
            {
                Name = registerDTO.RegisterRole
            };
            await Context.roles.AddAsync(roles);
            await Context .SaveChangesAsync();

            var userroles = new UserRoles
            {
                UID = user.UID,
                RId = roles.RId
            };
            await Context.usersRoles.AddAsync(userroles);
            await Context .SaveChangesAsync();

            return Ok("User registered successfully");


            
        }

        [HttpPost("Login")]
        [AllowAnonymous]  //yeh tha nahi jab backend proper chal raha tha frontend ke lie dala he 
        public async Task<ActionResult<TokenResponseDto?>> LoginUser(LoginDTO loginDTO)
        {
            // join ke elawa navigation properties (jaise public List<UserRoles>..)  ke through kar sakta tha user entities me lekin migration kharab hojate
            var userwithrole = await (from u in Context.users
                                      join ur in Context.usersRoles on u.UID equals ur.UID
                                      join r in Context.roles on ur.RId equals r.RId
                                      where u.Email == loginDTO.Email
                                      select new
                                      {
                                          User = u,
                                          Rolename = r.Name
                                      }).FirstOrDefaultAsync(); 
            

            if (userwithrole == null)
            {
                return BadRequest("User not found or role not assigned");
            }
            var Verify = passwordHasher.VerifyPassword(loginDTO.Passwordlogin, userwithrole.User.Salt, userwithrole.User.PasswordHash);
            if (!Verify)
            {
                return BadRequest("your password not matched");
            }
            var abc = await tokenService.LoginAsync(userwithrole.User, userwithrole.Rolename);
            return Ok(abc);

            
        }

        [HttpPost("refresh-token")]
        [AllowAnonymous]
        public async Task<ActionResult<TokenResponseDto?>> RefreshToken(RefreshTokenDto refreshTokenDto)
        {
            // Service ko sirf string bhejni hai
            var result = await tokenService.RefreshTokenAsync(refreshTokenDto.RefreshToken_dto);

            if (result == null)
            {
                return Unauthorized("Invalid or expired refresh token");
            }

            return Ok(new { result.AccessToken });
            
        }

        [HttpGet("login-google")] //GOOGLE CHALLENGE: user yeh url dega browser pe 
        public IActionResult LoginGoogle()
        {
            // Ye user ko Google ke login page par redirect karega
            var properties = new AuthenticationProperties
            {
                RedirectUri = Url.Action("GoogleResponse") // Login ke baad kahan ana hai
            };
            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet("google-response")] //GOOGLE CALLBACK: email, pass dene ke baad user yahan redirect hoga 
        public async Task<IActionResult> GoogleResponse()
        {
            // Google se user ka data lena
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!result.Succeeded)
                return BadRequest("Google authentication failed.");

            var claims = result.Principal.Identities.FirstOrDefault()?.Claims;

            var email = claims?.FirstOrDefault(x => x.Type == ClaimTypes.Email)?.Value;
            var name = claims?.FirstOrDefault(x => x.Type == ClaimTypes.Name)?.Value;

            if (string.IsNullOrEmpty(email)) return BadRequest("Email not found in Google account.");

            // Check: Kya ye user DB mein hai?
            var user = await Context.users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                // Naya user banayein (Social Registration)
                user = new Users
                {
                    Email = email,
                    FullName = name ?? "Google User",
                    Provider = "Google", // Mark as Google
                    CreatedAt = DateTime.UtcNow,
                    PasswordHash = "", // Social login mein password nahi hota
                    Salt = ""
                };
                await Context.users.AddAsync(user);
                await Context.SaveChangesAsync();

                // Default Role "Buyer" assign karein
                var buyerRole = await Context.roles.FirstOrDefaultAsync(r => r.Name == "Buyer");
                if (buyerRole != null)
                {
                    await Context.usersRoles.AddAsync(new UserRoles { UID = user.UID, RId = buyerRole.RId });
                    await Context.SaveChangesAsync();
                }
            }

            // User ka role nikalein
            var roleName = await (from ur in Context.usersRoles
                                  join r in Context.roles on ur.RId equals r.RId
                                  where ur.UID == user.UID
                                  select r.Name).FirstOrDefaultAsync();

            // Local JWT aur Refresh Token issue karein
            var tokenResponse = await tokenService.LoginAsync(user, roleName ?? "Buyer");

            // Temporary cookie delete karein
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // Token user ko dedein
            return Ok(tokenResponse);
        }

        // 1. ADMIN ENDPOINT (Sirf Testing ke liye)
        [HttpGet("admin-test")]
        [Authorize(Roles = "Admin")] // Sirf Admin access kar sakega
        public IActionResult AdminOnlyEndpoint()
        {
            return Ok("Welcome Admin! You have access to this sensitive endpoint.");
        }

        [HttpGet("Logs")] //system ke internal log su=irf admin dekhega 
        //[Authorize(Roles ="Admin")]
        public IActionResult GetSystemLogS()
        {
            var logs = LogStore.Logs.ToList();
            return Ok(logs);
        }
    }
}
//https://localhost:xxxx/api/auth/login-google USER YEH LINK BROWSER PE OPEN KAREGA Consent dene ke baad 
//https://localhost:7146/signin-google (redirect url,  .NET ka Google Middleware automatically request pakarta hai,
//Google se user ka profile (Claims) extract karta hai, aur ek Temporary Cookie bana deta ha

//middleware ka kaam khatam hoke https://localhost:7146/api/auth/google-response middleware request ko google-response method me 
//bhej deta he db me store karke local jwt aur refresh token generate karte hen