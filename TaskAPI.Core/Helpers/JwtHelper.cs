using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TaskAPI.Core.Rules.Business;
using TaskAPI.Core.Rules.Technical;

namespace TaskAPI.Core.Helpers
{
    public class JwtHelper(
        IConfiguration configuration,
        ILogger<JwtHelper> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        public string CreateRefreshToken() // token kavramları guvenlik acisindan bu tarz isimler kullanma
        {
            return MethodExecutor.Execute<string>(
                () =>
                {
                    return Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));

                }, logger, httpContextAccessor, nameof(CreateRefreshToken));
        }

        public string HashRefreshToken(string refreshToken)
        {
            return MethodExecutor.Execute<string>(
                () =>
                {
                    TokenRules.EnsureRefreshTokenFormat(refreshToken);

                    return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

                }, logger, httpContextAccessor, nameof(HashRefreshToken));
        }

        public (string AccessToken, DateTime ExpireAt) CreateAccessToken(int userId, string culture)
        {
            return MethodExecutor.Execute<(string AccessToken, DateTime ExpireAt)>(
                () =>
                {
                    var issuer = configuration["Jwt:Issuer"];
                    var audience = configuration["Jwt:Audience"];
                    var lifeTimeSeconds = configuration.GetValue<int>("Jwt:AccessTokenLifeTimeSeconds");
                    TokenRules.EnsureAccessTokenConfiguration(issuer, audience, lifeTimeSeconds);
                    var expireAt = DateTime.UtcNow.AddSeconds(lifeTimeSeconds);
                    var claims = new[]
                        {
                            new Claim("sub", userId.ToString(CultureInfo.InvariantCulture)),
                            new Claim("jti", Guid.NewGuid().ToString("N")),
                            new Claim(AccountRules.CultureClaim, AccountRules.ResolveCulture(culture)),
                        };
                    var signingKeyBase64 = configuration["Jwt:SigningKey"];
                    TokenRules.EnsureSigningKey(signingKeyBase64);
                    var keyBytes = Convert.FromBase64String(signingKeyBase64!);
                    TokenRules.EnsureSigningKeyLength(keyBytes.Length);
                    var securityKey = new SymmetricSecurityKey(keyBytes);
                    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                    var jwt = new JwtSecurityToken(
                        issuer: issuer,
                        audience: audience,
                        claims: claims,
                        expires: expireAt,
                        signingCredentials: credentials);

                    var token = new JwtSecurityTokenHandler().WriteToken(jwt);

                    return (AccessToken: token, ExpireAt: expireAt);
                }, logger, httpContextAccessor, nameof(CreateAccessToken));
        }
    }
}
