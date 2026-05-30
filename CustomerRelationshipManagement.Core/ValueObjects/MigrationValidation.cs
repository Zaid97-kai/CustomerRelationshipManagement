namespace CustomerRelationshipManagement.Core.ValueObjects
{
    /// <summary>
    /// Результат валидации миграции
    /// </summary>
    public class MigrationValidation
    {
        /// <summary>Возможна ли миграция</summary>
        public bool IsValid { get; set; } = true;

        /// <summary>Предупреждения (не критические, но могут привести к потере данных)</summary>
        public List<string> Warnings { get; set; } = new();

        /// <summary>Ошибки (критические, миграция невозможна)</summary>
        public List<string> Errors { get; set; } = new();

        /// <summary>Будет ли потеря данных при миграции</summary>
        public bool HasDataLoss => Warnings.Any(w =>
            w.Contains("удален") ||
            w.Contains("потеря") ||
            w.Contains("данных"));

        public void AddWarning(string warning)
        {
            Warnings.Add(warning);
        }

        public void AddError(string error)
        {
            Errors.Add(error);
            IsValid = false;
        }

        public override string ToString()
        {
            var messages = new List<string>();

            if (Errors.Any())
            {
                messages.Add($"ОШИБКИ ({Errors.Count}):");
                messages.AddRange(Errors.Select(e => $"  - {e}"));
            }

            if (Warnings.Any())
            {
                messages.Add($"ПРЕДУПРЕЖДЕНИЯ ({Warnings.Count}):");
                messages.AddRange(Warnings.Select(w => $"  - {w}"));
            }

            return string.Join(Environment.NewLine, messages);
        }
    }
}
