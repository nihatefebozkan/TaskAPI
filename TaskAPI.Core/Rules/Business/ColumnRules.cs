using System.Globalization;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;
using TaskAPI.Domain.Enums;

namespace TaskAPI.Core.Rules.Business
{
    public static class ColumnRules
    {
        public const int MinColumns = 2;
        public const int MaxNameLength = 50;

        // Sütunun türü yerinden çıkar; görevin durumu her zaman bulunduğu sütunun türüdür.
        public static TaskState KindAt(int index, int count)
        {
            if (index <= 0)
                return TaskState.Todo;

            return index >= count - 1 ? TaskState.Completed : TaskState.InProgress;
        }

        public static string ReviewName(CultureInfo culture)
        {
            return culture.TwoLetterISOLanguageName == "en" ? "Awaiting review" : "Onay bekliyor";
        }

        // Görev için sütun: istenen türün ilk sütunu ("Onay bekliyor" atlanır), yoksa başlangıç sütunu.
        public static (ProjectColumn Column, TaskState State) Pick(IReadOnlyList<ProjectColumn> columns, TaskState state)
        {
            for (var index = 0; index < columns.Count; index++)
            {
                if (!columns[index].IsReview && KindAt(index, columns.Count) == state)
                    return (columns[index], state);
            }

            return (columns[0], KindAt(0, columns.Count));
        }

        public static void EnsureNotReview(ProjectColumn column)
        {
            if (column.IsReview)
                throw new TaskApiException(ErrorCodes.ColumnLocked, "The review column is managed by the system.", 409);
        }

        // "Onay bekliyor" her zaman tamamlandı sütunundan hemen önce durur.
        public static void EnsureReviewBeforeLast(IReadOnlyList<ProjectColumn> orderedColumns)
        {
            var index = orderedColumns.ToList().FindIndex(column => column.IsReview);
            if (index >= 0 && index != orderedColumns.Count - 2)
                throw new TaskApiException(ErrorCodes.ColumnLocked, "The review column must stay right before the last column.", 409);
        }

        public static IReadOnlyList<string> DefaultNames(CultureInfo culture)
        {
            return culture.TwoLetterISOLanguageName == "en"
                ? ["To do", "In progress", "Done"]
                : ["Yapılacak", "Devam Ediyor", "Tamamlandı"];
        }

        public static string NormalizeName(string? name)
        {
            var trimmed = name?.Trim() ?? string.Empty;

            if (trimmed.Length == 0 || trimmed.Length > MaxNameLength)
                throw new TaskApiException(ErrorCodes.InvalidColumnName, $"Column name must be 1-{MaxNameLength} characters.", 400);

            return trimmed;
        }

        public static void EnsureUniqueName(IEnumerable<ProjectColumn> columns, string name, int? exceptId)
        {
            if (columns.Any(column => column.Id != exceptId && string.Equals(column.Name, name, StringComparison.CurrentCultureIgnoreCase)))
                throw new TaskApiException(ErrorCodes.ColumnNameInUse, "Another column already has this name.", 409);
        }

        public static ProjectColumn RequireColumn(ProjectColumn? column, int projectId)
        {
            if (column is null || column.ProjectId != projectId)
                throw new TaskApiException(ErrorCodes.ColumnNotFound, "Column not found.", 404);

            return column;
        }

        public static void EnsureCanDelete(int columnCount, int taskCount)
        {
            if (columnCount <= MinColumns)
                throw new TaskApiException(ErrorCodes.MinColumns, $"A board needs at least {MinColumns} columns.", 409);

            if (taskCount > 0)
                throw new TaskApiException(ErrorCodes.ColumnNotEmpty, "Move the tasks out of this column before deleting it.", 409);
        }

        // Yeni sıralama projenin bütün sütunlarını bir kez içermeli.
        public static void EnsureSameColumns(IEnumerable<ProjectColumn> columns, IReadOnlyCollection<int> columnIds)
        {
            var existing = columns.Select(column => column.Id).OrderBy(id => id);

            if (columnIds.Distinct().Count() != columnIds.Count || !existing.SequenceEqual(columnIds.OrderBy(id => id)))
                throw new TaskApiException(ErrorCodes.BadRequest, "Column order must contain every column exactly once.", 400);
        }

        // Yeni sütun varsayılan olarak tamamlandı sütunundan önceye eklenir; böylece mevcut türler değişmez.
        public static int ResolveInsertPosition(int? position, int count)
        {
            var last = Math.Max(count - 1, 0);
            return position is null ? last : Math.Clamp(position.Value, 0, count);
        }
    }
}
