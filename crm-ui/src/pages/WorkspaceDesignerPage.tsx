import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Plus, Trash2, Save, ChevronUp, ChevronDown,
  RefreshCw, CheckCircle2, AlertCircle, GripVertical,
  Layers, Users, Building2, ShoppingCart, Package, Tag,
  BarChart2, FileText, Briefcase, Star, Globe, Phone,
  Mail, Calendar, Truck, Wallet, ClipboardList, Database,
  Settings, Workflow, Search, ListChecks,
} from 'lucide-react';
import { workspaceApi } from '../api/workspace';
import { metaApi } from '../api/meta';
import type { WorkspaceConfig, WorkspaceSection, WorkspaceItem } from '../types/workspace';
import { WORKSPACE_ICONS } from '../types/workspace';
import type { ApiEntity } from '../types/api';

// ── Icon map ────────────────────────────────────────────────────────────────

const ICON_MAP: Record<string, React.ElementType> = {
  Users, Building2, ShoppingCart, Package, Tag, BarChart2, FileText,
  Briefcase, Star, Globe, Phone, Mail, Calendar, Truck, Wallet,
  ClipboardList, Layers, Database, Settings, Workflow, ListChecks,
};

function DynIcon({ name, className }: { name: string; className?: string }) {
  const Icon = ICON_MAP[name] ?? Layers;
  return <Icon className={className} />;
}

// ── helpers ──────────────────────────────────────────────────────────────────

function uid() { return crypto.randomUUID(); }

function blankSection(n: number): WorkspaceSection {
  return { id: uid(), label: `Section ${n}`, icon: 'Layers', order: n - 1, items: [] };
}

// ── Sub-components ───────────────────────────────────────────────────────────

function SectionRow({
  section, isSelected, onSelect, onMoveUp, onMoveDown, onDelete, canUp, canDown,
}: {
  section: WorkspaceSection;
  isSelected: boolean;
  onSelect: () => void;
  onMoveUp: () => void;
  onMoveDown: () => void;
  onDelete: () => void;
  canUp: boolean;
  canDown: boolean;
}) {
  return (
    <div
      onClick={onSelect}
      className={`group flex items-center gap-2 px-3 py-2.5 rounded-lg cursor-pointer transition-colors ${
        isSelected
          ? 'bg-brand-50 border border-brand-200'
          : 'hover:bg-slate-50 border border-transparent'
      }`}
    >
      <GripVertical className="w-3.5 h-3.5 text-slate-300 shrink-0" />
      <DynIcon name={section.icon} className="w-4 h-4 text-slate-500 shrink-0" />
      <div className="flex-1 min-w-0">
        <p className="text-sm font-medium text-slate-700 truncate">{section.label}</p>
        <p className="text-xs text-slate-400">{section.items.length} item{section.items.length !== 1 ? 's' : ''}</p>
      </div>
      <div className="flex items-center gap-0.5 opacity-0 group-hover:opacity-100 transition-opacity">
        <button onClick={e => { e.stopPropagation(); onMoveUp(); }} disabled={!canUp}
          className="p-0.5 rounded hover:bg-slate-200 disabled:opacity-30">
          <ChevronUp className="w-3 h-3 text-slate-500" />
        </button>
        <button onClick={e => { e.stopPropagation(); onMoveDown(); }} disabled={!canDown}
          className="p-0.5 rounded hover:bg-slate-200 disabled:opacity-30">
          <ChevronDown className="w-3 h-3 text-slate-500" />
        </button>
        <button onClick={e => { e.stopPropagation(); onDelete(); }}
          className="p-0.5 rounded hover:bg-red-100 text-slate-400 hover:text-red-500">
          <Trash2 className="w-3 h-3" />
        </button>
      </div>
    </div>
  );
}

function ItemRow({
  item, onMoveUp, onMoveDown, onDelete, canUp, canDown,
}: {
  item: WorkspaceItem;
  onMoveUp: () => void;
  onMoveDown: () => void;
  onDelete: () => void;
  canUp: boolean;
  canDown: boolean;
}) {
  return (
    <div className="group flex items-center gap-2 px-3 py-2 rounded-lg border border-slate-100 bg-white hover:border-slate-200">
      <GripVertical className="w-3.5 h-3.5 text-slate-300 shrink-0" />
      <div className="flex-1 min-w-0">
        <p className="text-sm font-medium text-slate-700 truncate">{item.label}</p>
        <p className="text-xs text-slate-400 font-mono">/entities/{item.entityName}/records</p>
      </div>
      <div className="flex items-center gap-0.5 opacity-0 group-hover:opacity-100 transition-opacity">
        <button onClick={onMoveUp} disabled={!canUp}
          className="p-0.5 rounded hover:bg-slate-100 disabled:opacity-30">
          <ChevronUp className="w-3 h-3 text-slate-500" />
        </button>
        <button onClick={onMoveDown} disabled={!canDown}
          className="p-0.5 rounded hover:bg-slate-100 disabled:opacity-30">
          <ChevronDown className="w-3 h-3 text-slate-500" />
        </button>
        <button onClick={onDelete}
          className="p-0.5 rounded hover:bg-red-100 text-slate-400 hover:text-red-500">
          <Trash2 className="w-3 h-3" />
        </button>
      </div>
    </div>
  );
}

// ── Main page ────────────────────────────────────────────────────────────────

export default function WorkspaceDesignerPage() {
  const navigate = useNavigate();

  const [config, setConfig] = useState<WorkspaceConfig | null>(null);
  const [entities, setEntities] = useState<ApiEntity[]>([]);
  const [selectedSectionId, setSelectedSectionId] = useState<string | null>(null);
  const [entitySearch, setEntitySearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [saved, setSaved] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    Promise.all([workspaceApi.get(), metaApi.getAll(false)])
      .then(([cfg, ents]) => {
        setConfig(cfg);
        setEntities(ents);
        if (cfg.sections.length > 0) setSelectedSectionId(cfg.sections[0].id);
      })
      .catch(err => setError(err instanceof Error ? err.message : 'Failed to load'))
      .finally(() => setLoading(false));
  }, []);

  // ── config mutation ───────────────────────────────────────────────────────

  function mutate(fn: (c: WorkspaceConfig) => WorkspaceConfig) {
    setConfig(prev => prev ? fn(prev) : prev);
  }

  function addSection() {
    if (!config) return;
    const s = blankSection(config.sections.length + 1);
    mutate(c => ({ ...c, sections: [...c.sections, s] }));
    setSelectedSectionId(s.id);
  }

  function updateSection(id: string, patch: Partial<WorkspaceSection>) {
    mutate(c => ({
      ...c,
      sections: c.sections.map(s => s.id === id ? { ...s, ...patch } : s),
    }));
  }

  function deleteSection(id: string) {
    mutate(c => ({ ...c, sections: c.sections.filter(s => s.id !== id) }));
    setSelectedSectionId(prev => {
      if (prev !== id) return prev;
      const remaining = config!.sections.filter(s => s.id !== id);
      return remaining[0]?.id ?? null;
    });
  }

  function moveSection(id: string, dir: 'up' | 'down') {
    mutate(c => {
      const secs = [...c.sections];
      const i = secs.findIndex(s => s.id === id);
      const j = dir === 'up' ? i - 1 : i + 1;
      if (j < 0 || j >= secs.length) return c;
      [secs[i], secs[j]] = [secs[j], secs[i]];
      return { ...c, sections: secs };
    });
  }

  function addItem(sectionId: string, entity: ApiEntity) {
    const item: WorkspaceItem = {
      id: uid(),
      label: entity.displayName || entity.name,
      entityName: entity.name,
      order: 0,
    };
    mutate(c => ({
      ...c,
      sections: c.sections.map(s =>
        s.id !== sectionId ? s : { ...s, items: [...s.items, item] }
      ),
    }));
  }

  function removeItem(sectionId: string, itemId: string) {
    mutate(c => ({
      ...c,
      sections: c.sections.map(s =>
        s.id !== sectionId ? s : { ...s, items: s.items.filter(i => i.id !== itemId) }
      ),
    }));
  }

  function moveItem(sectionId: string, itemId: string, dir: 'up' | 'down') {
    mutate(c => ({
      ...c,
      sections: c.sections.map(s => {
        if (s.id !== sectionId) return s;
        const items = [...s.items];
        const i = items.findIndex(x => x.id === itemId);
        const j = dir === 'up' ? i - 1 : i + 1;
        if (j < 0 || j >= items.length) return s;
        [items[i], items[j]] = [items[j], items[i]];
        return { ...s, items };
      }),
    }));
  }

  async function handleSave() {
    if (!config) return;
    setSaving(true);
    setError(null);
    try {
      const saved_ = await workspaceApi.save(config);
      setConfig(saved_);
      setSaved(true);
      setTimeout(() => setSaved(false), 2500);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(false);
    }
  }

  // ── derived ───────────────────────────────────────────────────────────────

  const selectedSection = config?.sections.find(s => s.id === selectedSectionId) ?? null;

  const placedEntityNames = new Set(
    selectedSection?.items.map(i => i.entityName) ?? []
  );

  const filteredEntities = entities.filter(e => {
    const q = entitySearch.toLowerCase();
    return (
      !placedEntityNames.has(e.name) &&
      (e.name.toLowerCase().includes(q) || (e.displayName ?? '').toLowerCase().includes(q))
    );
  });

  // ── render ────────────────────────────────────────────────────────────────

  if (loading) {
    return (
      <div className="flex items-center justify-center h-screen bg-slate-50">
        <RefreshCw className="w-6 h-6 text-brand-500 animate-spin" />
      </div>
    );
  }

  return (
    <div className="flex flex-col h-screen bg-slate-50">
      {/* Header */}
      <header className="bg-white border-b border-slate-200 px-6 py-3 flex items-center gap-4 shrink-0">
        <button onClick={() => navigate('/dev')}
          className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
          <ArrowLeft className="w-4 h-4" />
        </button>
        <div>
          <h1 className="font-semibold text-slate-800 text-sm">Workspace Designer</h1>
          <p className="text-xs text-slate-400">Configure the left navigation menu shown to users</p>
        </div>
        <div className="flex-1" />
        {error && (
          <div className="flex items-center gap-1.5 text-red-600 text-xs bg-red-50 border border-red-200 rounded-lg px-3 py-1.5">
            <AlertCircle className="w-3.5 h-3.5" /> {error}
          </div>
        )}
        <button onClick={handleSave} disabled={saving || !config}
          className="btn-primary text-sm gap-2">
          {saving ? <RefreshCw className="w-4 h-4 animate-spin" />
            : saved ? <CheckCircle2 className="w-4 h-4" />
            : <Save className="w-4 h-4" />}
          {saving ? 'Saving…' : saved ? 'Saved!' : 'Publish'}
        </button>
      </header>

      {config && (
        <div className="flex flex-1 overflow-hidden">

          {/* ── Left: section list ─────────────────────────────────────── */}
          <div className="w-64 bg-white border-r border-slate-200 flex flex-col shrink-0">
            <div className="px-4 py-3 border-b border-slate-200">
              <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide">Navigation Sections</p>
            </div>
            <div className="flex-1 overflow-y-auto p-2 space-y-1">
              {config.sections.length === 0 && (
                <p className="text-xs text-slate-400 text-center py-8">No sections yet.<br />Add one below.</p>
              )}
              {config.sections.map((s, i) => (
                <SectionRow
                  key={s.id}
                  section={s}
                  isSelected={selectedSectionId === s.id}
                  onSelect={() => setSelectedSectionId(s.id)}
                  onMoveUp={() => moveSection(s.id, 'up')}
                  onMoveDown={() => moveSection(s.id, 'down')}
                  onDelete={() => deleteSection(s.id)}
                  canUp={i > 0}
                  canDown={i < config.sections.length - 1}
                />
              ))}
            </div>
            <div className="p-3 border-t border-slate-200">
              <button onClick={addSection}
                className="btn-secondary w-full justify-center text-xs gap-1.5">
                <Plus className="w-3.5 h-3.5" /> Add Section
              </button>
            </div>
          </div>

          {/* ── Center: selected section canvas ───────────────────────── */}
          <div className="flex-1 flex flex-col overflow-hidden">
            {!selectedSection ? (
              <div className="flex-1 flex items-center justify-center text-slate-400">
                <div className="text-center">
                  <Layers className="w-10 h-10 mx-auto mb-3 opacity-30" />
                  <p className="text-sm">Select or create a section on the left</p>
                </div>
              </div>
            ) : (
              <>
                <div className="px-6 py-3 border-b border-slate-200 bg-white flex items-center gap-3">
                  <DynIcon name={selectedSection.icon} className="w-5 h-5 text-brand-600" />
                  <h2 className="font-semibold text-slate-700">{selectedSection.label}</h2>
                  <span className="text-xs text-slate-400 bg-slate-100 rounded-full px-2 py-0.5">
                    {selectedSection.items.length} records section{selectedSection.items.length !== 1 ? 's' : ''}
                  </span>
                </div>
                <div className="flex-1 overflow-y-auto p-6">
                  {selectedSection.items.length === 0 ? (
                    <div className="flex flex-col items-center justify-center h-full text-slate-400">
                      <ListChecks className="w-10 h-10 mb-3 opacity-30" />
                      <p className="text-sm">No items yet</p>
                      <p className="text-xs mt-1">Search for an entity on the right and click to add</p>
                    </div>
                  ) : (
                    <div className="space-y-2 max-w-lg">
                      {selectedSection.items.map((item, i) => (
                        <ItemRow
                          key={item.id}
                          item={item}
                          onMoveUp={() => moveItem(selectedSection.id, item.id, 'up')}
                          onMoveDown={() => moveItem(selectedSection.id, item.id, 'down')}
                          onDelete={() => removeItem(selectedSection.id, item.id)}
                          canUp={i > 0}
                          canDown={i < selectedSection.items.length - 1}
                        />
                      ))}
                    </div>
                  )}
                </div>
              </>
            )}
          </div>

          {/* ── Right: section properties + entity picker ─────────────── */}
          <div className="w-72 bg-white border-l border-slate-200 flex flex-col shrink-0">
            {selectedSection ? (
              <>
                {/* Section properties */}
                <div className="px-4 py-3 border-b border-slate-200">
                  <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-3">Section Properties</p>

                  <label className="block text-xs font-medium text-slate-600 mb-1">Label</label>
                  <input
                    value={selectedSection.label}
                    onChange={e => updateSection(selectedSection.id, { label: e.target.value })}
                    className="w-full rounded-lg border border-slate-200 px-3 py-1.5 text-sm focus:outline-none focus:ring-2 focus:ring-brand-500/30 mb-3"
                  />

                  <label className="block text-xs font-medium text-slate-600 mb-1">Icon</label>
                  <div className="grid grid-cols-5 gap-1">
                    {WORKSPACE_ICONS.map(name => (
                      <button
                        key={name}
                        title={name}
                        onClick={() => updateSection(selectedSection.id, { icon: name })}
                        className={`p-1.5 rounded-lg flex items-center justify-center transition-colors ${
                          selectedSection.icon === name
                            ? 'bg-brand-600 text-white'
                            : 'hover:bg-slate-100 text-slate-500'
                        }`}
                      >
                        <DynIcon name={name} className="w-4 h-4" />
                      </button>
                    ))}
                  </div>
                </div>

                {/* Entity picker */}
                <div className="flex flex-col flex-1 overflow-hidden">
                  <div className="px-4 py-3 border-b border-slate-200">
                    <p className="text-xs font-semibold text-slate-500 uppercase tracking-wide mb-2">Add Records Section</p>
                    <div className="relative">
                      <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" />
                      <input
                        value={entitySearch}
                        onChange={e => setEntitySearch(e.target.value)}
                        placeholder="Search entities…"
                        className="w-full rounded-lg border border-slate-200 pl-8 pr-3 py-1.5 text-xs focus:outline-none focus:ring-2 focus:ring-brand-500/30"
                      />
                    </div>
                  </div>
                  <div className="flex-1 overflow-y-auto p-2 space-y-1">
                    {filteredEntities.length === 0 && (
                      <p className="text-xs text-slate-400 text-center py-6">
                        {entities.length === 0 ? 'No entities defined yet' : 'All entities already added'}
                      </p>
                    )}
                    {filteredEntities.map(entity => (
                      <button
                        key={entity.id}
                        onClick={() => addItem(selectedSection.id, entity)}
                        className="w-full flex items-center gap-2 px-3 py-2 rounded-lg hover:bg-brand-50 hover:border-brand-200 border border-transparent text-left transition-colors"
                      >
                        <div className="w-6 h-6 rounded bg-slate-100 flex items-center justify-center text-xs font-bold text-slate-600 shrink-0">
                          {(entity.displayName || entity.name)[0].toUpperCase()}
                        </div>
                        <div className="flex-1 min-w-0">
                          <p className="text-xs font-medium text-slate-700 truncate">
                            {entity.displayName || entity.name}
                          </p>
                          <p className="text-xs text-slate-400 font-mono truncate">{entity.tableName}</p>
                        </div>
                        <Plus className="w-3.5 h-3.5 text-brand-500 shrink-0 opacity-0 group-hover:opacity-100" />
                      </button>
                    ))}
                  </div>
                </div>
              </>
            ) : (
              <div className="flex-1 flex items-center justify-center text-slate-400 p-6 text-center text-sm">
                Select a section to edit its properties and add entity record views.
              </div>
            )}
          </div>

        </div>
      )}
    </div>
  );
}
