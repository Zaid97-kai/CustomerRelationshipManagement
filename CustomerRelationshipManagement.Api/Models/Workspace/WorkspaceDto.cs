namespace CustomerRelationshipManagement.Api.Models.Workspace
{
    /// <summary>
    /// Root workspace configuration — one file per installation, stored in the Configuration project.
    /// Drives the dynamic left-side navigation in the CRM UI.
    /// </summary>
    public class WorkspaceConfigDto
    {
        public string Id { get; set; } = "default";
        public string Name { get; set; } = "Default Workspace";
        public DateTime UpdatedAt { get; set; }
        public List<WorkspaceSectionDto> Sections { get; set; } = new();
    }

    /// <summary>
    /// A top-level nav group (e.g. "Sales", "Support").
    /// Renders as a collapsible section in the sidebar.
    /// </summary>
    public class WorkspaceSectionDto
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Label { get; set; } = "New Section";

        /// <summary>Lucide icon name, e.g. "Users", "ShoppingCart", "Package".</summary>
        public string Icon { get; set; } = "Layers";

        public int Order { get; set; }
        public List<WorkspaceItemDto> Items { get; set; } = new();
    }

    /// <summary>
    /// One entry inside a section — links to an entity record list page.
    /// </summary>
    public class WorkspaceItemDto
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Label { get; set; } = string.Empty;

        /// <summary>The entity technical name (e.g. "contact").</summary>
        public string EntityName { get; set; } = string.Empty;

        /// <summary>Resolved at runtime: /entities/{EntityName}/records</summary>
        public int Order { get; set; }
    }
}
