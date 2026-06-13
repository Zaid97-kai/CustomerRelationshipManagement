namespace CustomerRelationshipManagement.Api.Models.Responses;

public sealed class SchemaDiffResponse
{
    public string EntityName { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public int MetaVersion { get; set; }
    public bool HasDifferences { get; set; }
    public int TotalChanges { get; set; }
    public IEnumerable<string> AddedColumns { get; set; } = Enumerable.Empty<string>();
    public IEnumerable<string> RemovedColumns { get; set; } = Enumerable.Empty<string>();
    public IEnumerable<string> ModifiedColumns { get; set; } = Enumerable.Empty<string>();
    public IEnumerable<string> AddedIndexes { get; set; } = Enumerable.Empty<string>();
    public IEnumerable<string> RemovedIndexes { get; set; } = Enumerable.Empty<string>();
}
