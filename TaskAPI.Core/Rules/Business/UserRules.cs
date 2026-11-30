using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Dtos;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static class UserRules
    {
        public static User RequireUser(User? user)
        {
            return user ?? throw new TaskApiException(ErrorCodes.UserNotFound, "User not found.", 404);
        }

        public static void EnsureFilter(UserFilterDto filter)
        {
            if (filter.Username?.Length > AccountRules.MaxUsernameLength)
                throw new TaskApiException(ErrorCodes.BadRequest, $"Username filter cannot exceed {AccountRules.MaxUsernameLength} characters.", 400);

            if (filter.CreatedFrom.HasValue && filter.CreatedTo.HasValue && filter.CreatedFrom.Value > filter.CreatedTo.Value)
                throw new TaskApiException(ErrorCodes.BadRequest, "Filter 'from' date cannot be after 'to' date.", 400);
        }
    }
}