import axios from 'axios';
import type {
  Package, CreatePackageRequest, UpdatePackageRequest,
  AddElementRequest, PackageExportBundle, ExportResult,
  ImportPreviewResult, ImportResult,
} from '../types/package';

const http = axios.create({ baseURL: '/api' });

export const packagesApi = {
  list(search?: string, status?: string): Promise<Package[]> {
    return http.get('/packages', { params: { search, status } }).then(r => r.data);
  },
  get(id: string): Promise<Package> {
    return http.get(`/packages/${id}`).then(r => r.data);
  },
  create(req: CreatePackageRequest): Promise<Package> {
    return http.post('/packages', req).then(r => r.data);
  },
  update(id: string, req: UpdatePackageRequest): Promise<Package> {
    return http.put(`/packages/${id}`, req).then(r => r.data);
  },
  delete(id: string): Promise<void> {
    return http.delete(`/packages/${id}`).then(() => undefined);
  },
  archive(id: string): Promise<Package> {
    return http.post(`/packages/${id}/archive`).then(r => r.data);
  },
  restore(id: string): Promise<Package> {
    return http.post(`/packages/${id}/restore`).then(r => r.data);
  },
  addElement(id: string, req: AddElementRequest): Promise<Package> {
    return http.post(`/packages/${id}/elements`, req).then(r => r.data);
  },
  removeElement(id: string, elementId: string): Promise<Package> {
    return http.delete(`/packages/${id}/elements/${elementId}`).then(r => r.data);
  },

  /** Returns a map of elementId → ownerPackageName for all elements already claimed by some package. */
  getClaimedElements(excludePackageId?: string): Promise<Record<string, string>> {
    return http.get('/packages/claimed-elements', { params: { excludePackageId } }).then(r => r.data);
  },

  /** Export — returns bundle directly (200) or {bundle, warnings} (207). */
  async exportBundle(id: string): Promise<ExportResult> {
    const res = await http.get(`/packages/${id}/export`, { validateStatus: s => s === 200 || s === 207 });
    if (res.status === 207) return res.data as ExportResult;
    return { bundle: res.data as PackageExportBundle, warnings: [] };
  },

  /** Preview import — classify elements, no writes. */
  previewImport(bundle: PackageExportBundle): Promise<ImportPreviewResult> {
    return http.post('/packages/import/preview', bundle).then(r => r.data);
  },

  /** Apply import with resolved conflicts. */
  applyImport(bundle: PackageExportBundle, resolutions: Record<string, 'overwrite' | 'skip'>): Promise<ImportResult> {
    return http.post('/packages/import/apply', { bundle, resolutions }).then(r => r.data);
  },
};

export function downloadExport(pkg: Package, result: ExportResult) {
  const bundle = result.bundle;
  const json = JSON.stringify(bundle, null, 2);
  const blob = new Blob([json], { type: 'application/json' });
  const url = URL.createObjectURL(blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = `${pkg.name.replace(/\s+/g, '_')}_v${pkg.version}.pkg`;
  a.click();
  URL.revokeObjectURL(url);
}

export function importFromFile(file: File): Promise<PackageExportBundle> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = e => {
      try { resolve(JSON.parse(e.target?.result as string)); }
      catch { reject(new Error('Invalid .pkg file')); }
    };
    reader.onerror = () => reject(new Error('Failed to read file'));
    reader.readAsText(file);
  });
}
