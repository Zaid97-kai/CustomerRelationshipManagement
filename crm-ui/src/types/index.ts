// Re-export API types as the canonical types used throughout the UI
export type { ApiEntity, ApiField, ApiFieldType, ApiIndex, CreateEntityPayload, CreateFieldPayload, PagedResponse } from './api';

// ── Auth ──────────────────────────────────────────────────────────────────────
export interface User {
  username: string;
  role: 'admin' | 'developer' | 'user';
}

// ── Nav ───────────────────────────────────────────────────────────────────────
export interface NavItem {
  id: string;
  label: string;
  icon?: string;
  path?: string;
  children?: NavItem[];
}
