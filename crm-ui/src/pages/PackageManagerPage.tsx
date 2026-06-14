import { useState, useEffect, useRef, useCallback } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import {
  ArrowLeft, Plus, Search, RefreshCw, AlertCircle,
  Package, MoreVertical, Archive, RotateCcw, Trash2,
  Download, Upload, Edit3, CheckCircle2, X,
  Database, FileText, Layers, Save, ExternalLink,
  Wrench,
} from 'lucide-react';
import { packagesApi, downloadExport, importFromFile } from '../api/packages';
import type { Package as Pkg, PackageStatus, ElementType, ImportPreviewResult, ImportResult, PackageExportBundle } from '../types/package';
import { ELEMENT_TYPE_LABEL, ELEMENT_TYPE_COLOR } from '../types/package';
import CreatePackageModal from '../components/Packages/CreatePackageModal';
import AddElementModal from '../components/Packages/AddElementModal';
import ImportPreviewModal from '../components/Packages/ImportPreviewModal';
import ImportResultModal from '../components/Packages/ImportResultModal';
import EntitySidebar from '../components/DevTool/EntitySidebar';
import EntityDetail from '../components/DevTool/EntityDetail';
import { metaApi } from '../api/meta';
import type { ApiEntity } from '../types/api';

// ── helpers ──────────────────────────────────────────────────────────────────

function relativeTime(iso: string) {
  const diff = Date.now() - new Date(iso).getTime();
  const m = Math.floor(diff / 60000);
  if (m < 1) return 'just now';
  if (m < 60) return `${m}m ago`;
  const h = Math.floor(m / 60);
  if (h < 24) return `${h}h ago`;
  return `${Math.floor(h / 24)}d ago`;
}

const ELEMENT_ICON: Record<ElementType, React.ElementType> = {
  entity: Database,
  page_schema: FileText,
  workspace: Layers,
};

type Tab = 'objects' | 'packages';

// ── Context menu ─────────────────────────────────────────────────────────────

function ContextMenu({
  pkg,
  onClose,
  onEdit,
  onArchive,
  onDelete,
  onExport,
}: {
  pkg: Pkg;
  onClose: () => void;
  onEdit: () => void;
  onArchive: () => void;
  onDelete: () => void;
  onExport: () => void;
}) {
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    function handler(e: MouseEvent) {
      if (ref.current && !ref.current.contains(e.target as Node)) onClose();
    }
    document.addEventListener('mousedown', handler);
    return () => document.removeEventListener('mousedown', handler);
  }, [onClose]);

  return (
    <div
      ref={ref}
      className="absolute right-2 top-8 z-50 bg-white rounded-xl shadow-lg border border-slate-200 py-1 w-44 text-sm"
    >
      <button onClick={() => { onEdit(); onClose(); }} className="flex items-center gap-2 w-full px-3 py-1.5 hover:bg-slate-50 text-slate-700">
        <Edit3 className="w-3.5 h-3.5" /> Edit
      </button>
      <button onClick={() => { onArchive(); onClose(); }} className="flex items-center gap-2 w-full px-3 py-1.5 hover:bg-slate-50 text-slate-700">
        {pkg.status === 'active'
          ? <><Archive className="w-3.5 h-3.5" /> Archive</>
          : <><RotateCcw className="w-3.5 h-3.5" /> Restore</>
        }
      </button>
      <button onClick={() => { onExport(); onClose(); }} className="flex items-center gap-2 w-full px-3 py-1.5 hover:bg-slate-50 text-slate-700">
        <Download className="w-3.5 h-3.5" /> Export
      </button>
      <div className="my-1 border-t border-slate-100" />
      <button onClick={() => { onDelete(); onClose(); }} className="flex items-center gap-2 w-full px-3 py-1.5 hover:bg-red-50 text-red-600">
        <Trash2 className="w-3.5 h-3.5" /> Delete
      </button>
    </div>
  );
}

// ── Edit inline form ──────────────────────────────────────────────────────────

function EditForm({ pkg, onSaved, onCancel }: { pkg: Pkg; onSaved: (p: Pkg) => void; onCancel: () => void }) {
  const [name, setName] = useState(pkg.name);
  const [description, setDescription] = useState(pkg.description ?? '');
  const [version, setVersion] = useState(pkg.version);
  const [saving, setSaving] = useState(false);

  async function submit(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      const updated = await packagesApi.update(pkg.id, { name, description: description || undefined, version });
      onSaved(updated);
    } finally { setSaving(false); }
  }

  return (
    <form onSubmit={submit} className="space-y-3">
      <div>
        <label className="block text-xs font-medium text-slate-600 mb-1">Name</label>
        <input value={name} onChange={e => setName(e.target.value)} required
          className="w-full rounded-lg border border-slate-200 px-3 py-1.5 text-sm focus:outline-none focus:ring-2 focus:ring-brand-500/30" />
      </div>
      <div>
        <label className="block text-xs font-medium text-slate-600 mb-1">Description</label>
        <textarea rows={2} value={description} onChange={e => setDescription(e.target.value)}
          className="w-full rounded-lg border border-slate-200 px-3 py-1.5 text-sm resize-none focus:outline-none focus:ring-2 focus:ring-brand-500/30" />
      </div>
      <div>
        <label className="block text-xs font-medium text-slate-600 mb-1">Version</label>
        <input value={version} onChange={e => setVersion(e.target.value)} pattern="\d+\.\d+\.\d+"
          className="w-full rounded-lg border border-slate-200 px-3 py-1.5 text-sm font-mono focus:outline-none focus:ring-2 focus:ring-brand-500/30" />
      </div>
      <div className="flex gap-2">
        <button type="button" onClick={onCancel} className="btn-secondary flex-1 text-xs">Cancel</button>
        <button type="submit" disabled={saving} className="btn-primary flex-1 text-xs gap-1.5">
          {saving ? <RefreshCw className="w-3 h-3 animate-spin" /> : <Save className="w-3 h-3" />}
          Save
        </button>
      </div>
    </form>
  );
}

// ── Objects tab ───────────────────────────────────────────────────────────────

interface LocationState { newEntityId?: string }

function ObjectsTab() {
  const navigate = useNavigate();
  const location = useLocation();
  const newEntityId = (location.state as LocationState | null)?.newEntityId;

  const [entities, setEntities] = useState<ApiEntity[]>([]);
  const [selected, setSelected] = useState<ApiEntity | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const loadEntities = useCallback(async (selectId?: string) => {
    setLoading(true);
    setError(null);
    try {
      const data = await metaApi.getAll(true);
      setEntities(data);
      setSelected(prev => {
        const targetId = selectId ?? prev?.id;
        if (targetId) return data.find(e => e.id === targetId) ?? data[0] ?? null;
        return data[0] ?? null;
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load entities');
    } finally { setLoading(false); }
  }, []);

  useEffect(() => { loadEntities(newEntityId); }, [loadEntities, newEntityId]);

  async function handleDelete(entity: ApiEntity) {
    if (!confirm(`Delete entity "${entity.name}" and its table "${entity.tableName}"? This cannot be undone.`)) return;
    try {
      await metaApi.delete(entity.name);
      setSelected(null);
      loadEntities();
    } catch (err: unknown) {
      const serverMsg =
        (err as { response?: { data?: { message?: string } } })?.response?.data?.message;
      alert(serverMsg ?? (err instanceof Error ? err.message : 'Delete failed'));
    }
  }

  return (
    <div className="flex flex-1 overflow-hidden">
      <EntitySidebar
        entities={entities}
        selectedId={selected?.id ?? null}
        loading={loading}
        onSelect={setSelected}
        onRefresh={loadEntities}
      />
      <main className="flex-1 overflow-y-auto bg-slate-50">
        {error ? (
          <div className="flex flex-col items-center justify-center h-full p-8 text-center">
            <div className="w-16 h-16 rounded-2xl bg-red-50 flex items-center justify-center mb-4">
              <AlertCircle className="w-8 h-8 text-red-400" />
            </div>
            <h3 className="text-base font-semibold text-slate-700 mb-1">Could not connect to API</h3>
            <p className="text-sm text-slate-500 mb-4 max-w-sm">{error}</p>
            <button onClick={() => loadEntities()} className="btn-secondary text-sm">Retry</button>
          </div>
        ) : loading && !selected ? (
          <div className="flex items-center justify-center h-full">
            <div className="w-8 h-8 border-2 border-brand-500 border-t-transparent rounded-full animate-spin" />
          </div>
        ) : !selected ? (
          <div className="flex flex-col items-center justify-center h-full text-center p-8">
            <div className="w-20 h-20 rounded-2xl bg-slate-100 flex items-center justify-center mb-4">
              <Database className="w-10 h-10 text-slate-300" />
            </div>
            <h3 className="text-lg font-semibold text-slate-700 mb-1">Select a Business Object</h3>
            <p className="text-sm text-slate-400 mb-6 max-w-sm">
              Choose an entity from the sidebar to view and edit its schema, or create a new one.
            </p>
            <button onClick={() => navigate('/dev/entities/new')} className="btn-primary">
              <Plus className="w-4 h-4" />
              New Business Object
            </button>
          </div>
        ) : (
          <EntityDetail
            entity={selected}
            onDelete={() => handleDelete(selected)}
            onRefresh={loadEntities}
          />
        )}
      </main>
    </div>
  );
}

// ── Packages tab ──────────────────────────────────────────────────────────────

function PackagesTab() {
  const navigate = useNavigate();

  const [packages, setPackages] = useState<Pkg[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState<PackageStatus | 'all'>('all');
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [contextMenuId, setContextMenuId] = useState<string | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [showCreate, setShowCreate] = useState(false);
  const [showAddElement, setShowAddElement] = useState(false);
  const [actionMsg, setActionMsg] = useState<string | null>(null);
  const [importPreview, setImportPreview] = useState<{ result: ImportPreviewResult; bundle: PackageExportBundle } | null>(null);
  const [importResult, setImportResult] = useState<ImportResult | null>(null);

  const importRef = useRef<HTMLInputElement>(null);
  const selected = packages.find(p => p.id === selectedId) ?? null;

  async function load() {
    setLoading(true);
    setError(null);
    try {
      const data = await packagesApi.list(
        search || undefined,
        statusFilter !== 'all' ? statusFilter : undefined,
      );
      setPackages(data);
      if (selectedId && !data.find(p => p.id === selectedId)) setSelectedId(null);
      if (!selectedId && data.length > 0) setSelectedId(data[0].id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load packages');
    } finally { setLoading(false); }
  }

  useEffect(() => { load(); }, [search, statusFilter]); // eslint-disable-line react-hooks/exhaustive-deps

  function flash(msg: string) {
    setActionMsg(msg);
    setTimeout(() => setActionMsg(null), 2500);
  }

  async function handleArchive(pkg: Pkg) {
    const updated = pkg.status === 'active'
      ? await packagesApi.archive(pkg.id)
      : await packagesApi.restore(pkg.id);
    setPackages(prev => prev.map(p => p.id === updated.id ? updated : p));
    flash(pkg.status === 'active' ? 'Package archived' : 'Package restored');
  }

  async function handleDelete(pkg: Pkg) {
    if (!confirm(`Delete package "${pkg.name}"? This will also delete its folder from the Configuration project.`)) return;
    await packagesApi.delete(pkg.id);
    setPackages(prev => prev.filter(p => p.id !== pkg.id));
    if (selectedId === pkg.id) setSelectedId(packages.find(p => p.id !== pkg.id)?.id ?? null);
    flash('Package deleted');
  }

  async function handleExport(pkg: Pkg) {
    const result = await packagesApi.exportBundle(pkg.id);
    downloadExport(pkg, result);
    flash('Exported');
  }

  async function handleFileSelect(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;
    e.target.value = '';
    try {
      const bundle = await importFromFile(file);
      const preview = await packagesApi.previewImport(bundle);
      setImportPreview({ result: preview, bundle });
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Failed to read or preview package');
    }
  }

  function openInEditor(elementType: string, elementName: string) {
    if (elementType === 'page_schema') navigate(`/entities/${elementName}/designer`);
  }

  return (
    <div className="flex flex-1 overflow-hidden">
      {/* ── Left panel: package list ─────────────────────────────────── */}
      <div className="w-72 bg-white border-r border-slate-200 flex flex-col shrink-0">
        <div className="p-3 border-b border-slate-200 space-y-2">
          <div className="relative">
            <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" />
            <input
              value={search}
              onChange={e => setSearch(e.target.value)}
              placeholder="Search packages…"
              className="w-full pl-8 pr-3 py-1.5 text-xs border border-slate-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-brand-500/30"
            />
          </div>
          <div className="flex gap-1">
            {(['all', 'active', 'archived'] as const).map(s => (
              <button
                key={s}
                onClick={() => setStatusFilter(s)}
                className={`flex-1 py-1 rounded-md text-xs font-medium transition-colors ${
                  statusFilter === s ? 'bg-brand-600 text-white' : 'text-slate-500 hover:bg-slate-100'
                }`}
              >
                {s.charAt(0).toUpperCase() + s.slice(1)}
              </button>
            ))}
          </div>
        </div>

        <div className="flex-1 overflow-y-auto">
          {loading && packages.length === 0 ? (
            <div className="flex justify-center py-10"><RefreshCw className="w-5 h-5 text-brand-500 animate-spin" /></div>
          ) : error ? (
            <div className="p-4 text-xs text-red-600 flex items-center gap-2"><AlertCircle className="w-4 h-4" />{error}</div>
          ) : packages.length === 0 ? (
            <div className="p-6 text-center text-xs text-slate-400">
              <Package className="w-8 h-8 mx-auto mb-2 opacity-30" />
              No packages yet.<br />Click "+ New Package" to create one.
            </div>
          ) : packages.map(pkg => (
            <div
              key={pkg.id}
              onClick={() => { setSelectedId(pkg.id); setEditingId(null); }}
              className={`relative group flex items-start gap-3 px-4 py-3 cursor-pointer border-b border-slate-100 transition-colors ${
                selectedId === pkg.id ? 'bg-brand-50 border-r-2 border-r-brand-600' : 'hover:bg-slate-50'
              }`}
            >
              <div className={`w-8 h-8 rounded-lg flex items-center justify-center text-sm font-bold shrink-0 mt-0.5 ${
                pkg.status === 'archived' ? 'bg-slate-200 text-slate-500' : 'bg-brand-100 text-brand-700'
              }`}>
                {pkg.name[0].toUpperCase()}
              </div>
              <div className="flex-1 min-w-0">
                <div className="flex items-center gap-1.5">
                  <p className={`text-sm font-medium truncate ${pkg.status === 'archived' ? 'text-slate-400' : 'text-slate-700'}`}>
                    {pkg.name}
                  </p>
                  {pkg.status === 'archived' && (
                    <span className="text-xs bg-slate-100 text-slate-500 rounded px-1.5 py-0.5 shrink-0">archived</span>
                  )}
                </div>
                <div className="flex items-center gap-2 mt-0.5 flex-wrap">
                  <span className="text-xs text-slate-400 font-mono">v{pkg.version}</span>
                  <span className="text-xs text-slate-300">·</span>
                  <span className="text-xs text-slate-400">{pkg.elements.length} elements</span>
                  <span className="text-xs text-slate-300">·</span>
                  <span className="text-xs text-slate-400">{relativeTime(pkg.updatedAt)}</span>
                </div>
              </div>

              <div className="relative shrink-0">
                <button
                  onClick={e => { e.stopPropagation(); setContextMenuId(contextMenuId === pkg.id ? null : pkg.id); }}
                  className="p-0.5 rounded opacity-0 group-hover:opacity-100 hover:bg-slate-200 transition-all"
                >
                  <MoreVertical className="w-3.5 h-3.5 text-slate-500" />
                </button>
                {contextMenuId === pkg.id && (
                  <ContextMenu
                    pkg={pkg}
                    onClose={() => setContextMenuId(null)}
                    onEdit={() => { setSelectedId(pkg.id); setEditingId(pkg.id); }}
                    onArchive={() => handleArchive(pkg)}
                    onDelete={() => handleDelete(pkg)}
                    onExport={() => handleExport(pkg)}
                  />
                )}
              </div>
            </div>
          ))}
        </div>

        <div className="p-3 border-t border-slate-200 space-y-2">
          {actionMsg && (
            <div className="flex items-center gap-1.5 text-emerald-700 text-xs bg-emerald-50 border border-emerald-200 rounded-lg px-3 py-1.5">
              <CheckCircle2 className="w-3.5 h-3.5" /> {actionMsg}
            </div>
          )}
          <input ref={importRef} type="file" accept=".pkg,.json" className="hidden" onChange={handleFileSelect} />
          <div className="flex gap-2">
            <button onClick={() => importRef.current?.click()} className="btn-secondary text-xs gap-1.5 flex-1">
              <Upload className="w-3.5 h-3.5" /> Import
            </button>
            <button onClick={() => setShowCreate(true)} className="btn-primary text-xs gap-1.5 flex-1">
              <Plus className="w-3.5 h-3.5" /> New
            </button>
          </div>
        </div>
      </div>

      {/* ── Main panel: package detail ─────────────────────────────────── */}
      <div className="flex-1 overflow-y-auto p-6 bg-slate-50">
        {!selected ? (
          <div className="flex flex-col items-center justify-center h-full text-slate-400">
            <Package className="w-12 h-12 mb-3 opacity-30" />
            <p className="text-sm">Select a package to view its contents</p>
          </div>
        ) : (
          <div className="max-w-3xl mx-auto space-y-5">
            {/* Package header card */}
            <div className="bg-white rounded-2xl border border-slate-200 p-6">
              {editingId === selected.id ? (
                <EditForm
                  pkg={selected}
                  onSaved={updated => {
                    setPackages(prev => prev.map(p => p.id === updated.id ? updated : p));
                    setEditingId(null);
                    flash('Changes saved');
                  }}
                  onCancel={() => setEditingId(null)}
                />
              ) : (
                <>
                  <div className="flex items-start gap-4">
                    <div className={`w-12 h-12 rounded-xl flex items-center justify-center text-xl font-bold shrink-0 ${
                      selected.status === 'archived' ? 'bg-slate-200 text-slate-500' : 'bg-brand-100 text-brand-700'
                    }`}>
                      {selected.name[0].toUpperCase()}
                    </div>
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center gap-2 flex-wrap">
                        <h2 className="text-lg font-bold text-slate-800">{selected.name}</h2>
                        <span className="text-xs bg-slate-100 text-slate-600 rounded-full px-2 py-0.5 font-mono">v{selected.version}</span>
                        <span className={`text-xs rounded-full px-2 py-0.5 font-medium ${
                          selected.status === 'active' ? 'bg-emerald-100 text-emerald-700' : 'bg-slate-100 text-slate-500'
                        }`}>
                          {selected.status}
                        </span>
                      </div>
                      {selected.description && <p className="text-sm text-slate-500 mt-1">{selected.description}</p>}
                      <div className="flex items-center gap-3 mt-2 text-xs text-slate-400 flex-wrap">
                        {selected.author && <span>by <span className="font-medium text-slate-600">{selected.author}</span></span>}
                        <span>Created {relativeTime(selected.createdAt)}</span>
                        <span>Updated {relativeTime(selected.updatedAt)}</span>
                      </div>
                    </div>
                  </div>
                  <div className="flex gap-2 mt-4 flex-wrap">
                    <button onClick={() => setEditingId(selected.id)} className="btn-secondary text-xs gap-1.5">
                      <Edit3 className="w-3.5 h-3.5" /> Edit
                    </button>
                    <button onClick={() => handleArchive(selected)} className="btn-secondary text-xs gap-1.5">
                      {selected.status === 'active'
                        ? <><Archive className="w-3.5 h-3.5" /> Archive</>
                        : <><RotateCcw className="w-3.5 h-3.5" /> Restore</>
                      }
                    </button>
                    <button onClick={() => handleExport(selected)} className="btn-secondary text-xs gap-1.5">
                      <Download className="w-3.5 h-3.5" /> Export .pkg
                    </button>
                    <button onClick={() => handleDelete(selected)}
                      className="btn-secondary text-xs gap-1.5 text-red-600 hover:border-red-300 hover:bg-red-50 ml-auto">
                      <Trash2 className="w-3.5 h-3.5" /> Delete
                    </button>
                  </div>
                </>
              )}
            </div>

            {/* Elements */}
            <div className="bg-white rounded-2xl border border-slate-200 overflow-hidden">
              <div className="flex items-center px-5 py-3.5 border-b border-slate-200">
                <h3 className="font-semibold text-slate-700 text-sm">
                  Elements
                  <span className="ml-2 text-xs font-normal text-slate-400 bg-slate-100 rounded-full px-2 py-0.5">
                    {selected.elements.length}
                  </span>
                </h3>
                <div className="flex-1" />
                <button onClick={() => setShowAddElement(true)} className="btn-primary text-xs gap-1.5">
                  <Plus className="w-3.5 h-3.5" /> Add Element
                </button>
              </div>

              {selected.elements.length === 0 ? (
                <div className="flex flex-col items-center justify-center py-12 text-slate-400 text-center">
                  <Layers className="w-8 h-8 mb-2 opacity-30" />
                  <p className="text-sm">No elements yet</p>
                  <p className="text-xs mt-1">Add objects or pages using "Add Element"</p>
                </div>
              ) : (
                <table className="w-full text-sm">
                  <thead className="bg-slate-50 border-b border-slate-200">
                    <tr>
                      <th className="px-5 py-2.5 text-left text-xs font-medium text-slate-500 uppercase tracking-wide">Type</th>
                      <th className="px-5 py-2.5 text-left text-xs font-medium text-slate-500 uppercase tracking-wide">Name</th>
                      <th className="px-5 py-2.5 text-left text-xs font-medium text-slate-500 uppercase tracking-wide">Added</th>
                      <th className="px-5 py-2.5 text-right text-xs font-medium text-slate-500 uppercase tracking-wide">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {selected.elements.map(el => {
                      const Icon = ELEMENT_ICON[el.elementType as ElementType] ?? Layers;
                      return (
                        <tr key={el.elementId} className="hover:bg-slate-50 group transition-colors">
                          <td className="px-5 py-3">
                            <span className={`inline-flex items-center gap-1.5 text-xs font-medium rounded-full px-2 py-0.5 ${ELEMENT_TYPE_COLOR[el.elementType as ElementType] ?? 'bg-slate-100 text-slate-600'}`}>
                              <Icon className="w-3 h-3" />
                              {ELEMENT_TYPE_LABEL[el.elementType as ElementType] ?? el.elementType}
                            </span>
                          </td>
                          <td className="px-5 py-3 font-medium text-slate-700">{el.elementName}</td>
                          <td className="px-5 py-3 text-slate-400 text-xs">{relativeTime(el.addedAt)}</td>
                          <td className="px-5 py-3 text-right">
                            <div className="flex items-center justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                              <button
                                onClick={() => openInEditor(el.elementType, el.elementName)}
                                title="Open in editor"
                                className="p-1.5 rounded-lg hover:bg-slate-200 text-slate-400 hover:text-slate-700"
                              >
                                <ExternalLink className="w-3.5 h-3.5" />
                              </button>
                              <button
                                onClick={async () => {
                                  const updated = await packagesApi.removeElement(selected.id, el.elementId);
                                  setPackages(prev => prev.map(p => p.id === updated.id ? updated : p));
                                }}
                                title="Remove from package"
                                className="p-1.5 rounded-lg hover:bg-red-100 text-slate-400 hover:text-red-600"
                              >
                                <X className="w-3.5 h-3.5" />
                              </button>
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              )}
            </div>
          </div>
        )}
      </div>

      {showCreate && (
        <CreatePackageModal
          onCreated={() => { setShowCreate(false); load(); }}
          onClose={() => setShowCreate(false)}
        />
      )}
      {showAddElement && selected && (
        <AddElementModal
          pkg={selected}
          onUpdated={updated => setPackages(prev => prev.map(p => p.id === updated.id ? updated : p))}
          onClose={() => setShowAddElement(false)}
        />
      )}
      {importPreview && (
        <ImportPreviewModal
          previewResult={importPreview.result}
          bundle={importPreview.bundle}
          onApplied={result => { setImportPreview(null); setImportResult(result); }}
          onClose={() => setImportPreview(null)}
        />
      )}
      {importResult && (
        <ImportResultModal
          result={importResult}
          onClose={() => { setImportResult(null); load(); }}
        />
      )}
    </div>
  );
}

// ── Combined page ─────────────────────────────────────────────────────────────

export default function PackageManagerPage() {
  const navigate = useNavigate();
  const [tab, setTab] = useState<Tab>('objects');

  return (
    <div className="flex flex-col h-screen overflow-hidden bg-white">
      {/* Header */}
      <header className="shrink-0 border-b border-slate-200 bg-white">
        <div className="flex items-center gap-4 px-5 h-14">
          <button onClick={() => navigate('/')} className="btn-ghost gap-1.5 text-slate-600">
            <ArrowLeft className="w-4 h-4" />
            Back
          </button>

          <div className="flex items-center gap-2 pl-2 border-l border-slate-200">
            <div className="flex items-center justify-center w-7 h-7 rounded-lg bg-brand-600">
              <Wrench className="w-3.5 h-3.5 text-white" />
            </div>
            <div>
              <span className="font-semibold text-slate-800 text-sm">Package Manager</span>
              <span className="ml-2 text-xs text-slate-400">Schema & Package Studio</span>
            </div>
          </div>

          {/* Tabs */}
          <div className="flex items-center gap-1 ml-4 bg-slate-100 rounded-lg p-1">
            <button
              onClick={() => setTab('objects')}
              className={`flex items-center gap-1.5 px-3 py-1.5 rounded-md text-xs font-medium transition-colors ${
                tab === 'objects' ? 'bg-white text-slate-800 shadow-sm' : 'text-slate-500 hover:text-slate-700'
              }`}
            >
              <Database className="w-3.5 h-3.5" />
              Business Objects
            </button>
            <button
              onClick={() => setTab('packages')}
              className={`flex items-center gap-1.5 px-3 py-1.5 rounded-md text-xs font-medium transition-colors ${
                tab === 'packages' ? 'bg-white text-slate-800 shadow-sm' : 'text-slate-500 hover:text-slate-700'
              }`}
            >
              <Package className="w-3.5 h-3.5" />
              Packages
            </button>
          </div>
        </div>
      </header>

      {/* Tab content */}
      {tab === 'objects' ? <ObjectsTab /> : <PackagesTab />}
    </div>
  );
}
