namespace TaskAPI.Core.Helpers
{
    public static class UtcDate
    {
        public static DateTime AsUtc(DateTime value)
        {
            return value.Kind == DateTimeKind.Local
                ? value.ToUniversalTime()
                : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        public static DateTime TruncateToMinute(DateTime value)
        {
            var utcValue = AsUtc(value);

            return new DateTime(utcValue.Year, utcValue.Month, utcValue.Day, utcValue.Hour, utcValue.Minute, 0, DateTimeKind.Utc);
        }
    }
}