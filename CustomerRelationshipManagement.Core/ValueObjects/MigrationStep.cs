namespace CustomerRelationshipManagement.Core.ValueObjects
{
    /// <summary>
    /// Шаг миграции
    /// </summary>
    public class MigrationStep
    {
        /// <summary>Описание шага</summary>
        public string Description { get; set; }

        /// <summary>SQL скрипт для выполнения</summary>
        public string Sql { get; set; }

        /// <summary>Деструктивная ли операция (удаление данных)</summary>
        public bool IsDestructive { get; set; }

        /// <summary>Статус выполнения</summary>
        public MigrationStepStatus Status { get; set; }

        /// <summary>Сообщение об ошибке (если есть)</summary>
        public string ErrorMessage { get; set; }

        /// <summary>Время выполнения</summary>
        public TimeSpan? Duration { get; set; }

        /// <summary>Количество затронутых записей</summary>
        public int? RowsAffected { get; set; }

        public override string ToString()
        {
            return $"[{Status}] {Description} - {(Duration.HasValue ? $"{Duration.Value.TotalMilliseconds}ms" : "не выполнено")}";
        }
    }

    /// <summary>
    /// Статус шага миграции
    /// </summary>
    public enum MigrationStepStatus
    {
        /// <summary>Ожидает выполнения</summary>
        Pending = 0,

        /// <summary>Выполнен успешно</summary>
        Executed = 1,

        /// <summary>Ошибка при выполнении</summary>
        Failed = 2,

        /// <summary>Пропущен (например, по запросу пользователя)</summary>
        Skipped = 3,

        /// <summary>Откат изменений</summary>
        RolledBack = 4
    }
}
