export interface WorkspaceItem {
  id: string;
  label: string;
  entityName: string;
  order: number;
}

export interface WorkspaceSection {
  id: string;
  label: string;
  icon: string;
  order: number;
  items: WorkspaceItem[];
}

export interface WorkspaceConfig {
  id: string;
  name: string;
  updatedAt: string;
  sections: WorkspaceSection[];
}

/** All icon names that the workspace designer exposes as choices. */
export const WORKSPACE_ICONS = [
  'Users', 'Building2', 'ShoppingCart', 'Package', 'Tag',
  'BarChart2', 'FileText', 'Briefcase', 'Star', 'Globe',
  'Phone', 'Mail', 'Calendar', 'Truck', 'Wallet',
  'ClipboardList', 'Layers', 'Database', 'Settings', 'Workflow',
] as const;

export type WorkspaceIconName = (typeof WORKSPACE_ICONS)[number];
