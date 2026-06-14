// ── Exact shapes returned by the .NET API ────────────────────────────────────
// Enums are serialised as strings (JsonStringEnumConverter is configured).

export type ApiFieldType =
  | 'String' | 'Int' | 'Long' | 'Decimal' | 'Bool'
  | 'DateTime' | 'Date' | 'Time' | 'Guid' | 'Json'
  | 'Money' | 'Email' | 'Url' | 'Phone' | 'Color'
  | 'Enum' | 'Binary' | 'Reference';

export interface ApiField {
  id: string;
  name: string;
  columnName: string;
  type: ApiFieldType;
  typeName: string;
  cSharpType: string;
  isPrimaryKey: boolean;
  isForeignKey: boolean;
  referenceEntityName: string | null;
  isNullable: boolean;
  maxLength: number | null;
  defaultValue: string | null;
  isUnique: boolean;
  isIndexed: boolean;
  displayName: string;
  displayOrder: number;
}

export interface ApiIndex {
  id: string;
  name: string;
  fields: string[];
  type: string;
}

export interface ApiEntity {
  id: string;
  name: string;
  tableName: string;
  displayName: string;
  description: string | null;
  schemaVersion: number;
  enableSoftDelete: boolean;
  enableAudit: boolean;
  displayValueFieldName: string | null;
  createdAt: string;
  updatedAt: string | null;
  fields: ApiField[];
  indexes: ApiIndex[];
}

// ── Request payloads ──────────────────────────────────────────────────────────

export interface CreateFieldPayload {
  name: string;
  columnName: string;
  type: ApiFieldType;
  isPrimaryKey?: boolean;
  isForeignKey?: boolean;
  referenceEntityName?: string;
  isNullable?: boolean;
  maxLength?: number;
  defaultValue?: string;
  precision?: number;
  scale?: number;
  isUnique?: boolean;
  isIndexed?: boolean;
  displayName?: string;
  displayOrder?: number;
  validationRegex?: string;
  allowedValues?: string[];
}

export interface CreateEntityPayload {
  name: string;
  tableName: string;
  displayName?: string;
  description?: string;
  enableSoftDelete?: boolean;
  enableAudit?: boolean;
  displayValueFieldName?: string | null;
  fields: CreateFieldPayload[];
}

// ── Data API ──────────────────────────────────────────────────────────────────

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNext: boolean;
  hasPrev: boolean;
}

export interface InsertResponse {
  id: string;
  message: string;
  data: Record<string, unknown>;
}

export interface UpdateResponse {
  rowsAffected: number;
  message: string;
}
