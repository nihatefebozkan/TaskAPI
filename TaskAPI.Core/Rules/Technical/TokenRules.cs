using TaskAPI.Core.Exceptions;

namespace TaskAPI.Core.Rules.Technical
{
    public static class TokenRules
    {
        public static void EnsureAccessTokenConfiguration(string? issuer, string? audience, int lifeTimeSeconds)
        {
            if (string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience) || lifeTimeSeconds <= 0)
                throw new TaskApiException(ErrorCodes.InternalServerError, "Failed to generate access token.");
        }

        public static void EnsureSigningKey(string? signingKeyBase64)
        {
            if (string.IsNullOrEmpty(signingKeyBase64))
                throw new TaskApiException(ErrorCodes.InternalServerError, "Failed to generate access token.");
        }

        public static void EnsureSigningKeyLength(int length)
        {
            if (length < 32)
                throw new TaskApiException(ErrorCodes.InternalServerError, "Failed to generate access token.");
        }

        public static void EnsureRefreshTokenFormat(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken) || refreshToken.Length != 86 || refreshToken.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-' && character != '_'))
                throw new TaskApiException(ErrorCodes.BadRequest, "Invalid refresh token format.", 400);
        }

        public static void EnsureRefreshTokenLifetime(int lifeTimeSeconds)
        {
            if (lifeTimeSeconds <= 0)
                throw new TaskApiException(ErrorCodes.InternalServerError, "Refresh token configuration is invalid.", 500);
        }

        public static void EnsureAuthenticationConfiguration(string? issuer, string? audience, string? signingKeyBase64)
        {
            if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(signingKeyBase64))
                throw new InvalidOperationException("JWT configuration is missing.");
        }

        public static void EnsureAuthenticationKeyLength(int length)
        {
            if (length < 32)
                throw new InvalidOperationException("JWT signing key must contain at least 32 bytes.");
        }
    }
}
