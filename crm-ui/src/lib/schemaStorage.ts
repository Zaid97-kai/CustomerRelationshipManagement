/**
 * Schema storage backed by the /api/pages REST endpoint.
 * Schemas are persisted as .schema.json files on the server.
 *
 * Async variants (listSchemasAsync / getSchemaAsync / getDefaultSchemaAsync / saveSchemaAsync)
 * are the primary API. The legacy sync stubs are kept for the fallback auto-form in
 * DynamicRecordPage (which will be updated separately to use the async path).
 */
import { pagesApi } from '../api/pages';
import type { PageSchema } from '../types/pageSchema';

export type { PageSchemaMeta } from '../api/pages';

// ── Async API (primary) ───────────────────────────────────────────────────────

export async function listSchemasAsync(entityName: string) {
  return pagesApi.list(entityName);
}

export async function getSchemaAsync(id: string): Promise<PageSchema | null> {
  try { return await pagesApi.get(id); }
  catch { return null; }
}

export async function getDefaultSchemaAsync(entityName: string): Promise<PageSchema | null> {
  const entries = await pagesApi.list(entityName);
  if (!entries.length) return null;
  return getSchemaAsync(entries[0].id);
}

export async function saveSchemaAsync(schema: PageSchema): Promise<PageSchema> {
  return pagesApi.save(schema);
}

export async function deleteSchemaAsync(id: string): Promise<void> {
  return pagesApi.delete(id);
}

// ── Export / Import helpers (unchanged) ──────────────────────────────────────

export function exportSchema(schema: PageSchema): void {
  const blob = new Blob([JSON.stringify(schema, null, 2)], { type: 'application/json' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `${schema.entityName}_${schema.name.replace(/\s+/g, '_')}.schema.json`;
  a.click();
  URL.revokeObjectURL(url);
}

export function importSchemaFromFile(file: File): Promise<PageSchema> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = e => {
      try { resolve(JSON.parse(e.target?.result as string)); }
      catch { reject(new Error('Invalid schema file')); }
    };
    reader.onerror = () => reject(new Error('Failed to read file'));
    reader.readAsText(file);
  });
}
