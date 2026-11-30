using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Access
{
    public static class AccountAccessRules
    {
        public static User RequireLoginUser(User? user)
        {
            return user ?? throw new TaskApiException(ErrorCodes.Unauthorized, "Invalid username or password.", 401);
        }

        public static void EnsurePassword(bool verified)
        {
            if (!verified)
                throw new TaskApiException(ErrorCodes.Unauthorized, "Invalid username or password.", 401);
        }
        public static void EnsureCurrentPassword(bool verified)
        {
            if (!verified)
                throw new TaskApiException(ErrorCodes.InvalidPassword, "Current password is incorrect.", 400);
        }

        public static void EnsurePasswordChanged(bool changed)
        {
            if (!changed)
                throw new TaskApiException(ErrorCodes.Conflict, "Account changed. Please try again.", 409);
        }
        public const int MaxSessionsPerUser = 10;

        public static UserSession RequireSession(UserSession? session, DateTime now)
        {
            if (session is null || session.ExpireAt <= now)
                throw new TaskApiException(ErrorCodes.Unauthorized, "Refresh token is invalid or expired.", 401);

            return session;
        }

        public static User RequireRefreshUser(User? user)
        {
            return user ?? throw new TaskApiException(ErrorCodes.Unauthorized, "Refresh token is invalid or expired.", 401);
        }

        // Yeni şifre eskisiyle aynı olamaz.
        public static void EnsureNewPassword(bool sameAsCurrent)
        {
            if (sameAsCurrent)
                throw new TaskApiException(ErrorCodes.SamePassword, "The new password must be different from the current one.", 400);
        }

        public static void EnsureRefreshRotation(bool rotated)
        {
            if (!rotated)
                throw new TaskApiException(ErrorCodes.Unauthorized, "Refresh token is invalid or expired.", 401);
        }
    }
}
