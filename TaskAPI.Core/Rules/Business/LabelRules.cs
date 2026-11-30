using System.Text.RegularExpressions;
using TaskAPI.Core.Exceptions;
using TaskAPI.Domain.Entities;

namespace TaskAPI.Core.Rules.Business
{
    public static partial class LabelRules
    {
        public const int MaxNameLength = 30;
        public const int MaxLabelsPerProject = 50;
        public const int MaxLabelsPerTask = 10;

        public static string NormalizeName(string? name)
        {
            var trimmed = name?.Trim() ?? string.Empty;

            if (trimmed.Length == 0 || trimmed.Length > MaxNameLength)
                throw new TaskApiException(ErrorCodes.InvalidLabelName, $"Label name must be 1-{MaxNameLength} characters.", 400);

            return trimmed;
        }

        // Renk #RRGGBB biçiminde saklanır.
        public static string NormalizeColor(string? color)
        {
            var trimmed = color?.Trim() ?? string.Empty;

            if (!ColorPattern().IsMatch(trimmed))
                throw new TaskApiException(ErrorCodes.InvalidLabelColor, "Label color must be in #RRGGBB format.", 400);

            return trimmed.ToUpperInvariant();
        }

        public static void EnsureUniqueName(IEnumerable<ProjectLabel> labels, string name, int? exceptId)
        {
            if (labels.Any(label => label.Id != exceptId && string.Equals(label.Name, name, StringComparison.CurrentCultureIgnoreCase)))
                throw new TaskApiException(ErrorCodes.LabelNameInUse, "Another label already has this name.", 409);
        }

        public static void EnsureCanAdd(int count)
        {
            if (count >= MaxLabelsPerProject)
                throw new TaskApiException(ErrorCodes.InvalidLabels, $"A project can have at most {MaxLabelsPerProject} labels.", 400);
        }

        public static ProjectLabel RequireLabel(ProjectLabel? label, int? projectId = null)
        {
            if (label is null || (projectId.HasValue && label.ProjectId != projectId.Value))
                throw new TaskApiException(ErrorCodes.LabelNotFound, "Label not found.", 404);

            return label;
        }

        // Göreve takılacak etiketler o projenin olmalı.
        public static List<int> EnsureTaskLabels(IReadOnlyCollection<int>? labelIds, IEnumerable<ProjectLabel> projectLabels)
        {
            var ids = (labelIds ?? []).Distinct().ToList();
            var known = projectLabels.Select(label => label.Id).ToHashSet();

            if (ids.Count > MaxLabelsPerTask || ids.Any(id => !known.Contains(id)))
                throw new TaskApiException(ErrorCodes.InvalidLabels, $"Labels must belong to the project (at most {MaxLabelsPerTask}).", 400);

            return ids;
        }

        [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
        private static partial Regex ColorPattern();
    }
}
