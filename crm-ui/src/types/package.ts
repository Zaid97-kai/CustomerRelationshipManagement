export type PackageStatus = 'active' | 'archived';

export type ElementType = 'entity' | 'page_schema' | 'workspace';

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

export interface PackageManifest {
  id: string;
  name: string;
  description?: string;
  version: string;
  author?: string;
  createdAt: string;
  updatedAt: string;
  elements: { elementId: string; elementType: string; elementName: string }[];
  dependencies: string[];
}

export interface PackageExportBundle {
  formatVersion: string;
  manifest: PackageManifest;
  elementData: Record<string, unknown>;
}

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
