using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TaskAPI.Core.Helpers;

namespace TaskAPI.DataAccess.Configurations
{
    // Veritabanındaki bütün DateTime değerleri UTC'dir. Okunan değer Kind=Utc işaretlenir;
    // böylece JSON'a "Z" ile yazılır ve istemcide saat kayması olmaz.
    public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => UtcDate.AsUtc(value),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public class NullableUtcDateTimeConverter() : ValueConverter<DateTime?, DateTime?>(
        value => value.HasValue ? UtcDate.AsUtc(value.Value) : value,
        value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
}
