namespace TaskAPI.API.Hubs
{
    public static class NotificationGroups
    {
        public static string User(int userId) => $"user:{userId}";
        public static string Project(int projectId) => $"project:{projectId}";
    }
}
