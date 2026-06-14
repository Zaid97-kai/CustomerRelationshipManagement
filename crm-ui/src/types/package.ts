export type PackageStatus = 'active' | 'archived';

export type ElementType = 'entity' | 'page_schema' | 'workspace';

export type ElementConflictStatus = 'new' | 'identical' | 'conflict' | 'missing_source';

export type ConflictResolution = 'overwrite' | 'skip';

export interface PackageElement {
  elementId: string;
  elementType: ElementType;
  elementName: string;
  addedAt: string;
}

export interface Package {
  id: string;
  name: string;
  description?: string;
  version: string;
  author?: string;
  status: PackageStatus;
  createdAt: string;
  updatedAt: string;
  filePath?: string;
  elements: PackageElement[];
  dependencies: string[];
}

export interface CreatePackageRequest {
  name: string;
  description?: string;
  author?: string;
}

export interface UpdatePackageRequest {
  name?: string;
  description?: string;
  version?: string;
}

export interface AddElementRequest {
  elementId: string;
  elementType: ElementType;
  elementName: string;
}

export interface ManifestElementRef {
  elementType: string;
  elementName: string;
}

export interface PackageManifest {
  id: string;
  name: string;
  description?: string;
  version: string;
  author?: string;
  createdAt: string;
  updatedAt: string;
  elements: ManifestElementRef[];
  dependencies: string[];
}

export interface PackageExportBundle {
  formatVersion: string;
  manifest: PackageManifest;
  /** Keys are "elementType:elementName" */
  elementData: Record<string, unknown>;
}

export interface ExportWarning {
  elementType: string;
  elementName: string;
  reason: string;
}

export interface ExportResult {
  bundle: PackageExportBundle;
  warnings: ExportWarning[];
}

// ── Import preview ────────────────────────────────────────────────────────────

export interface DependencyWarning {
  packageName: string;
  installed: boolean;
}

export interface ImportPreviewElement {
  elementType: string;
  elementName: string;
  status: ElementConflictStatus;
  incoming?: unknown;
  existing?: unknown;
}

export interface ImportPreviewResult {
  packageName: string;
  packageVersion: string;
  formatVersionCompatible: boolean;
  elements: ImportPreviewElement[];
  dependencyWarnings: DependencyWarning[];
}

// ── Import apply ──────────────────────────────────────────────────────────────

export interface ImportSummary {
  created: number;
  updated: number;
  skipped: number;
  failed: number;
}

export interface ImportElementOutcome {
  elementType: string;
  elementName: string;
  outcome: 'created' | 'updated' | 'skipped' | 'failed';
}

export interface ImportResult {
  packageId: string;
  packageName: string;
  packageVersion: string;
  summary: ImportSummary;
  elements: ImportElementOutcome[];
  errors: string[];
  dependencyWarnings: DependencyWarning[];
}

// ── UI helpers ────────────────────────────────────────────────────────────────

export const ELEMENT_TYPE_LABEL: Record<ElementType, string> = {
  entity: 'Object',
  page_schema: 'Page',
  workspace: 'Section',
};

export const ELEMENT_TYPE_COLOR: Record<ElementType, string> = {
  entity: 'bg-blue-100 text-blue-700',
  page_schema: 'bg-violet-100 text-violet-700',
  workspace: 'bg-teal-100 text-teal-700',
};

export const CONFLICT_STATUS_LABEL: Record<ElementConflictStatus, string> = {
  new: 'New',
  identical: 'Identical',
  conflict: 'Conflict',
  missing_source: 'Missing',
};

export const CONFLICT_STATUS_COLOR: Record<ElementConflictStatus, string> = {
  new: 'bg-emerald-100 text-emerald-700',
  identical: 'bg-slate-100 text-slate-500',
  conflict: 'bg-amber-100 text-amber-700',
  missing_source: 'bg-red-100 text-red-600',
};
