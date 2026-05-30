namespace CustomerRelationshipManagement.Core.ValueObjects
{
    /// <summary>
    /// Результат выполнения миграции
    /// </summary>
    public class MigrationResult
    {
        /// <summary>Успешность выполнения</summary>
        public bool Success { get; set; }

        /// <summary>Список выполненных шагов</summary>
        public List<MigrationStep> Steps { get; set; } = new();

        /// <summary>Список ошибок</summary>
        public List<string> Errors { get; set; } = new();

        /// <summary>Новая версия схемы после миграции</summary>
        public int NewVersion { get; set; }

        /// <summary>Время начала миграции</summary>
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Время окончания миграции</summary>
        public DateTime? CompletedAt { get; set; }

        /// <summary>Общая длительность миграции</summary>
        public TimeSpan? Duration => CompletedAt.HasValue ? CompletedAt.Value - StartedAt : null;

        /// <summary>Количество успешных шагов</summary>
        public int SuccessfulSteps => Steps.Count(s => s.Status == MigrationStepStatus.Executed);

        /// <summary>Количество неудачных шагов</summary>
        public int FailedSteps => Steps.Count(s => s.Status == MigrationStepStatus.Failed);

        /// <summary>Количество пропущенных шагов</summary>
        public int SkippedSteps => Steps.Count(s => s.Status == MigrationStepStatus.Skipped);

        public void Complete()
        {
            CompletedAt = DateTime.UtcNow;
        }

        public void AddError(string error)
        {
            Errors.Add(error);
            Success = false;
        }

        public void AddStep(MigrationStep step)
        {
            Steps.Add(step);
        }

        public override string ToString()
        {
            var result = Success ? "✅ УСПЕШНО" : "❌ ОШИБКА";
            result += $" | Шагов: {Steps.Count} (✅ {SuccessfulSteps}, ❌ {FailedSteps}, ⏭ {SkippedSteps})";
            if (Duration.HasValue)
            {
                result += $" | Время: {Duration.Value.TotalMilliseconds:F0}ms";
            }
            if (Errors.Any())
            {
                result += $"\nОшибки: {string.Join("; ", Errors)}";
            }
            return result;
        }
    }
}
