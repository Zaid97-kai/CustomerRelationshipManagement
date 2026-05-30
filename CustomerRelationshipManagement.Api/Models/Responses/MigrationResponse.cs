using CustomerRelationshipManagement.Core.ValueObjects;

namespace CustomerRelationshipManagement.Api.Models.Responses
{
    /// <summary>
    /// Ответ на миграцию
    /// </summary>
    public class MigrationResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int NewVersion { get; set; }
        public List<MigrationStepResponse> Steps { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public List<string> Errors { get; set; } = new();
        public TimeSpan Duration { get; set; }

        public static MigrationResponse FromResult(MigrationResult result, TimeSpan duration)
        {
            return new MigrationResponse
            {
                Success = result.Success,
                NewVersion = result.NewVersion,
                Steps = result.Steps.Select(s => new MigrationStepResponse
                {
                    Description = s.Description,
                    Status = s.Status.ToString(),
                    IsDestructive = s.IsDestructive,
                    Error = s.ErrorMessage
                }).ToList(),
                Errors = result.Errors,
                Duration = duration
            };
        }
    }

    /// <summary>
    /// Шаг миграции в ответе
    /// </summary>
    public class MigrationStepResponse
    {
        public string Description { get; set; }
        public string Status { get; set; }
        public bool IsDestructive { get; set; }
        public string Error { get; set; }
    }
}
