using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using TaskAPI.Core.Rules.Technical;

namespace TaskAPI.DataAccess.Configurations
{
    public static class JwtAuthenticationConfiguration
    {
        public static IServiceCollection AddJwtAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var issuer = configuration["Jwt:Issuer"];
            var audience = configuration["Jwt:Audience"];
            var signingKeyBase64 = configuration["Jwt:SigningKey"];

            TokenRules.EnsureAuthenticationConfiguration(issuer, audience, signingKeyBase64);
            var keyBytes = Convert.FromBase64String(signingKeyBase64!);
            TokenRules.EnsureAuthenticationKeyLength(keyBytes.Length);

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;

                    options.TokenValidationParameters =
                        new TokenValidationParameters
                        {
                            ValidateIssuerSigningKey = true,
                            IssuerSigningKey =
                                new SymmetricSecurityKey(keyBytes),
                            ValidAlgorithms =
                                new[] { SecurityAlgorithms.HmacSha256 },

                            ValidateIssuer = true,
                            ValidIssuer = issuer,

                            ValidateAudience = true,
                            ValidAudience = audience,

                            ValidateLifetime = true,
                            RequireExpirationTime = true,
                            RequireSignedTokens = true,
                            ClockSkew = TimeSpan.Zero
                        };
                    // SignalR WebSocket bağlantısı başlık gönderemez; anahtar yalnız /hubs için sorgudan okunur.
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];

                            if (!string.IsNullOrEmpty(accessToken) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                                context.Token = accessToken;

                            return System.Threading.Tasks.Task.CompletedTask;
                        }
                    };
                    //options.Events = new JwtBearerEvents()
                    //{
                    //    OnChallenge = context =>
                    //    {
                    //        if (context.AuthenticateFailure is SecurityTokenExpiredException)

                    //        {
                    //            context.HandleResponse();
                    //            context.Response.StatusCode = 498; // Invalid Token
                    //        }

                    //        return Task.CompletedTask;
                    //    }
                    //};
                });

            services.AddAuthorization();

            return services;
        }
    }
}

