//using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using StudentApi.DataSimulation;
using StudentApi.DTOs.Auth;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
namespace StudentApi.Controllers
{
    [Route("api/Auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        
        private readonly ILogger<AuthController> _Logger;
        public AuthController(ILogger<AuthController> logger)
        {
            _Logger = logger;
        }
        [HttpPost("Login")]
        [EnableRateLimiting("AuthLimiter")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";

            var student = DataSimulation.StudentDataSimulation.StudentsList.FirstOrDefault(st => st.Email == request.Email);

            if (student == null)
            {
                _Logger.LogWarning(
                    "Falied Login Attempt (email not found ). Email = {Email}, IP = {ip}",
                    request.Email,
                    ip
                    );
                return Unauthorized("Invalied Credentials");
            }
            bool isvaliedPassword =
                BCrypt.Net.BCrypt.Verify(request.Password, student.PasswordHash);

            if (!isvaliedPassword)
            {
                _Logger.LogWarning(
                    "Failed Login Attempt (Bad Password). Email = {Email}, IP = {ip}",
                    request.Email,
                    ip
                    );

                return Unauthorized("Invalied Credentials");
            }

            Claim[] claims = new[]
            {

                new Claim(ClaimTypes.NameIdentifier,student.Id.ToString()),
                new Claim(ClaimTypes.Email, request.Email),
                new Claim(ClaimTypes.Role,student.Role)
            };
            var secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
            if (string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException("JWT Secret Key Is not configured");
            }
            var Key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));


            var creds = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: "StudentApi",
                audience: "StudentApiUsers",
                claims: claims,
                expires: DateTime.Now.AddSeconds(10),
                signingCredentials: creds
            );
            var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

            var RefreshToken = GenerateRefreshToken();

            student.RefreshTokenHash = BCrypt.Net.BCrypt.HashPassword(RefreshToken);
            student.RefreshTokenExpireAt = DateTime.UtcNow.AddDays(7);
            student.RefreshTokenRevokedAt = null;

            return Ok(new TokenResponse
            {
                AccessToken = accessToken,
                RefreshToken = RefreshToken
            });

        }

        [HttpPost("Refresh")]
        [EnableRateLimiting("AuthLimiter")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public IActionResult Refresh([FromBody] RefreshRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "UnKnown";

            var student = DataSimulation.StudentDataSimulation.StudentsList
                .FirstOrDefault(s => s.Email == request.Email);

            var AdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "Unknown";

            if (student == null)
            {
                _Logger.LogWarning(
                    "Invalid refresh token Attempt. Email ={email}, IP ={ip}",
                    request.Email,
                    ip
                    );

                return Unauthorized("Invalied Refresh Request");
            }
            if (student.RefreshTokenRevokedAt != null)
            {
                _Logger.LogWarning(
                   "Revoked refresh token Attempt. Email ={email}, IP ={ip}",
                   request.Email,
                   ip
                   );

                return Unauthorized("Refresh Tokent Is Revoked");
            }
            if (student.RefreshTokenRevokedAt == null && student.RefreshTokenExpireAt < DateTime.UtcNow)
            {
                _Logger.LogWarning(
                   "Expired refresh token Attempt. Email ={email}, IP ={ip}",
                   request.Email,
                   ip
                   );

                return Unauthorized("Refresh Tokent Expired");
            }

            bool refreshValid = BCrypt.Net.BCrypt.Verify(request.RefreshToken, student.RefreshTokenHash);
            if (!refreshValid)
            {
                _Logger.LogWarning(
                "Invalid refresh token Attempt. Email ={email}, IP ={ip}",
                request.Email,
                ip
                );

                Unauthorized("Invalid Refresh Token");
            }

            

            var Claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier,student.Id.ToString()),
                new Claim(ClaimTypes.Email,student.Email),
                new Claim(ClaimTypes.Role,student.Role)
            };

            var secretKey = Environment.GetEnvironmentVariable("JWT_SECRET_KEY");
            if (string.IsNullOrWhiteSpace(secretKey))
            {
                throw new InvalidOperationException("JWT Secret Key Is not configured");
            }
            var Key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

            var creds = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256);

            var jwt = new JwtSecurityToken
                (
                issuer: "StudentApi",
                audience: "StudentApiUsers",
                claims: Claims,
                expires: DateTime.UtcNow.AddMinutes(30),
                signingCredentials: creds
                );
            var newAccessToken = new JwtSecurityTokenHandler().WriteToken(jwt);

            var newRefreshToken = GenerateRefreshToken();
            student.RefreshTokenExpireAt = DateTime.UtcNow.AddDays(7);
            student.RefreshTokenHash = BCrypt.Net.BCrypt.HashPassword(newRefreshToken);
            student.RefreshTokenRevokedAt = null;

            return Ok(new TokenResponse
            {
                AccessToken= newAccessToken,
                RefreshToken= newRefreshToken,
            });


        }

        [HttpPost("Logout")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public IActionResult Logout([FromBody] LogoutRequest request)
        {
            var student = StudentDataSimulation.StudentsList.FirstOrDefault(s =>s.Email == request.Email);

            if (student == null)
                return Ok();

            bool RefreshValid = BCrypt.Net.BCrypt.Verify(request.RefreshToken, student.RefreshTokenHash);
            if (!RefreshValid)
                return Ok();


            student.RefreshTokenRevokedAt = DateTime.UtcNow;
            return Ok("Logged Out Successfully");
        }

        private static string GenerateRefreshToken()
        {
            var bytes = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

      
    }
}
