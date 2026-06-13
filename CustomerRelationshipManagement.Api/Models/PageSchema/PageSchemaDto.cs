namespace CustomerRelationshipManagement.Api.Models.PageSchema
{
    /// <summary>
    /// Complete page schema — serialised as a .schema.json file and served via /api/pages.
    /// The structure mirrors the TypeScript PageSchema type used by the front-end designer.
    /// </summary>
    public class PageSchemaDto
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string EntityName { get; set; }
        public string Title { get; set; }
        public int Version { get; set; } = 1;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<PageSectionDto> Sections { get; set; } = new();
    }

    public class PageSectionDto
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public bool Collapsible { get; set; }
        public int Columns { get; set; } = 2;
        public List<PageItemDto> Items { get; set; } = new();
    }

    /// <summary>
    /// Represents one item on the canvas — either a field widget or a spacer.
    /// The <see cref="Kind"/> discriminator determines which properties are relevant.
    /// </summary>
    public class PageItemDto
    {
        public string Id { get; set; }

        /// <summary>"field" | "spacer"</summary>
        public string Kind { get; set; } = "field";

        public int ColSpan { get; set; } = 1;

        // ── Field-specific (null/default for spacers) ──────────────────────
        public string FieldId { get; set; }
        public string FieldName { get; set; }
        public string FieldType { get; set; }

        /// <summary>
        /// One of: text, textarea, password, number, toggle, checkbox,
        ///         date, datetime, time, select, radio, lookup,
        ///         email, url, phone, color, code
        /// </summary>
        public string DisplayType { get; set; }

        public string Label { get; set; }
        public string Placeholder { get; set; }
        public string HelpText { get; set; }
        public bool Required { get; set; }
        public bool ReadOnly { get; set; }

        /// <summary>Allowed values for select / radio display types.</summary>
        public List<string>? AllowedValues { get; set; }

        public VisibilityConditionDto? Visibility { get; set; }
    }

    /// <summary>Show/hide rule evaluated at runtime against the current record values.</summary>
    public class VisibilityConditionDto
    {
        public string FieldName { get; set; }

        /// <summary>"=" | "!=" | "empty" | "not-empty"</summary>
        public string Op { get; set; }

        public string Value { get; set; }
    }

    /// <summary>Lightweight listing entry — returned by GET /api/pages without full section data.</summary>
    public class PageSchemaMeta
    {
        public string Id { get; set; }
        public string EntityName { get; set; }
        public string Name { get; set; }
        public string Title { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
