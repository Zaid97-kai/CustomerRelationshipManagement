import { useState, useEffect, useRef } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Save, Download, Upload, Play, Plus, Trash2,
  ChevronUp, ChevronDown, Eye, Layers, RefreshCw,
  AlertCircle, GripVertical, Settings2, Columns2, PanelLeft,
  CheckCircle2,
} from 'lucide-react';
import { metaApi } from '../api/meta';
import type { ApiEntity, ApiField } from '../types/api';
import type {
  PageSchema, PageSection, PageFieldItem,
  DisplayType,
} from '../types/pageSchema';
import {
  DISPLAY_TYPES_FOR, DISPLAY_TYPE_LABEL, defaultDisplayType,
} from '../types/pageSchema';
import {
  listSchemasAsync, getSchemaAsync, saveSchemaAsync,
  exportSchema, importSchemaFromFile,
} from '../lib/schemaStorage';

// ─── helpers ────────────────────────────────────────────────────────────────

function uid() { return crypto.randomUUID(); }

const TYPE_BADGE: Record<string, string> = {
  String:'bg-blue-100 text-blue-700', Int:'bg-purple-100 text-purple-700',
  Long:'bg-violet-100 text-violet-700', Decimal:'bg-orange-100 text-orange-700',
  Bool:'bg-teal-100 text-teal-700', DateTime:'bg-pink-100 text-pink-700',
  Date:'bg-rose-100 text-rose-700', Time:'bg-red-100 text-red-700',
  Guid:'bg-slate-100 text-slate-600', Json:'bg-lime-100 text-lime-700',
  Money:'bg-emerald-100 text-emerald-700', Email:'bg-cyan-100 text-cyan-700',
  Url:'bg-sky-100 text-sky-700', Phone:'bg-indigo-100 text-indigo-700',
  Color:'bg-fuchsia-100 text-fuchsia-700', Enum:'bg-amber-100 text-amber-700',
  Binary:'bg-stone-100 text-stone-600',
  Reference:'bg-green-100 text-green-700',
};

const GRID: Record<number, string> = { 1:'grid-cols-1', 2:'grid-cols-2', 3:'grid-cols-3' };
const SPAN: Record<number, string> = { 1:'col-span-1', 2:'col-span-2', 3:'col-span-3' };

function newSection(n = 1): PageSection {
  return { id: uid(), title: `Section ${n}`, collapsible: false, columns: 2, items: [] };
}

function makeBlankSchema(entity: ApiEntity, schemaName: string): PageSchema {
  const now = new Date().toISOString();
  return {
    id: '',  // empty → POST (server assigns ID)
    name: schemaName,
    entityName: entity.name,
    title: `${entity.displayName || entity.name} — ${schemaName}`,
    version: 1,
    createdAt: now,
    updatedAt: now,
    sections: [newSection(1)],
  };
}

// ─── drag data (carried in a ref, avoids state renders) ─────────────────────

type DragSource =
  | { from: 'palette'; field: ApiField }
  | { from: 'canvas'; sectionId: string; itemId: string };

// ─── sub-components ─────────────────────────────────────────────────────────

function FieldWidget({
  item, sectionColumns, isSelected,
  onSelect, onRemove, onMoveUp, onMoveDown, canMoveUp, canMoveDown,
  onDragStart,
}: {
  item: PageFieldItem;
  sectionColumns: number;
  isSelected: boolean;
  onSelect: () => void;
  onRemove: () => void;
  onMoveUp: () => void;
  onMoveDown: () => void;
  canMoveUp: boolean;
  canMoveDown: boolean;
  onDragStart: () => void;
}) {
  return (
    <div
      draggable
      onDragStart={e => { e.stopPropagation(); onDragStart(); }}
      onClick={e => { e.stopPropagation(); onSelect(); }}
      className={`group relative flex items-start gap-2 p-3 rounded-xl border-2 cursor-pointer transition-all select-none
        ${isSelected
          ? 'border-brand-500 bg-brand-50 shadow-md shadow-brand-100'
          : 'border-slate-200 bg-white hover:border-slate-300 hover:shadow-sm'
        }
        ${SPAN[Math.min(item.colSpan, sectionColumns)]}`}
    >
      <GripVertical className="w-4 h-4 text-slate-300 mt-0.5 shrink-0" />
      <div className="flex-1 min-w-0">
        <div className="flex items-center gap-1.5 flex-wrap">
          <span className="text-sm font-semibold text-slate-800 truncate">{item.label || item.fieldName}</span>
          {item.required && <span className="text-red-500 text-xs">*</span>}
          {item.readOnly && <span className="text-xs bg-slate-100 text-slate-500 rounded px-1">read-only</span>}
        </div>
        <div className="flex items-center gap-1.5 mt-1 flex-wrap">
          <span className={`text-xs font-medium px-1.5 py-0.5 rounded ${TYPE_BADGE[item.fieldType] ?? 'bg-slate-100 text-slate-600'}`}>
            {item.fieldType}
          </span>
          <span className="text-xs text-slate-400">→ {DISPLAY_TYPE_LABEL[item.displayType]}</span>
          {item.colSpan > 1 && (
            <span className="text-xs text-slate-400 flex items-center gap-0.5">
              <Columns2 className="w-3 h-3" />{item.colSpan}col
            </span>
          )}
        </div>
        {item.visibility && (
          <p className="text-xs text-amber-600 mt-1">
            Shown when {item.visibility.fieldName} {item.visibility.op} {item.visibility.value}
          </p>
        )}
      </div>
      {/* actions */}
      <div className="flex flex-col gap-0.5 opacity-0 group-hover:opacity-100 transition-opacity shrink-0">
        <button onClick={e => { e.stopPropagation(); onMoveUp(); }} disabled={!canMoveUp}
          className="p-0.5 rounded hover:bg-slate-200 text-slate-400 disabled:opacity-20">
          <ChevronUp className="w-3 h-3" />
        </button>
        <button onClick={e => { e.stopPropagation(); onMoveDown(); }} disabled={!canMoveDown}
          className="p-0.5 rounded hover:bg-slate-200 text-slate-400 disabled:opacity-20">
          <ChevronDown className="w-3 h-3" />
        </button>
        <button onClick={e => { e.stopPropagation(); onRemove(); }}
          className="p-0.5 rounded hover:bg-red-100 text-slate-400 hover:text-red-600">
          <Trash2 className="w-3 h-3" />
        </button>
      </div>
    </div>
  );
}

function SectionBlock({
  section, selectedId, isDragOver,
  onSelect, onSelectSection,
  onDragOver, onDragLeave, onDrop,
  onSectionAction, onItemAction,
  sectionIndex, sectionCount,
}: {
  section: PageSection;
  selectedId: string | null;
  isDragOver: boolean;
  onSelect: (id: string) => void;
  onSelectSection: (id: string) => void;
  onDragOver: () => void;
  onDragLeave: () => void;
  onDrop: (insertBefore?: number) => void;
  onSectionAction: (action: 'remove' | 'moveUp' | 'moveDown' | 'update', data?: Partial<PageSection>) => void;
  onItemAction: (sectionId: string, action: 'remove' | 'moveUp' | 'moveDown', itemId: string) => void;
  sectionIndex: number;
  sectionCount: number;
}) {
  const isSelected = selectedId === section.id;
  const dropRef = useRef<HTMLDivElement>(null);

  return (
    <div
      onClick={e => { e.stopPropagation(); onSelectSection(section.id); }}
      className={`rounded-2xl border-2 transition-all ${
        isSelected ? 'border-brand-400' : isDragOver ? 'border-brand-300 bg-brand-50/50' : 'border-slate-200'
      }`}
    >
      {/* Section header */}
      <div className="flex items-center gap-2 px-4 py-3 border-b border-slate-100">
        <GripVertical className="w-4 h-4 text-slate-300 shrink-0" />
        <input
          className="flex-1 text-sm font-semibold text-slate-700 bg-transparent focus:outline-none focus:bg-white focus:ring-2 focus:ring-brand-500/30 rounded px-1 -mx-1"
          value={section.title}
          onChange={e => onSectionAction('update', { title: e.target.value })}
          onClick={e => e.stopPropagation()}
        />
        {/* Column count */}
        <div className="flex gap-0.5 shrink-0">
          {[1, 2, 3].map(c => (
            <button key={c}
              onClick={e => { e.stopPropagation(); onSectionAction('update', { columns: c as 1|2|3 }); }}
              className={`w-6 h-6 text-xs rounded font-mono transition-colors ${
                section.columns === c ? 'bg-brand-600 text-white' : 'bg-slate-100 text-slate-500 hover:bg-slate-200'
              }`}
            >{c}</button>
          ))}
        </div>
        <div className="flex gap-0.5 shrink-0">
          <button onClick={e => { e.stopPropagation(); onSectionAction('moveUp'); }} disabled={sectionIndex === 0}
            className="p-1 rounded text-slate-400 hover:text-slate-700 hover:bg-slate-100 disabled:opacity-20">
            <ChevronUp className="w-3.5 h-3.5" />
          </button>
          <button onClick={e => { e.stopPropagation(); onSectionAction('moveDown'); }} disabled={sectionIndex === sectionCount - 1}
            className="p-1 rounded text-slate-400 hover:text-slate-700 hover:bg-slate-100 disabled:opacity-20">
            <ChevronDown className="w-3.5 h-3.5" />
          </button>
          <button onClick={e => { e.stopPropagation(); onSectionAction('remove'); }}
            className="p-1 rounded text-slate-400 hover:text-red-600 hover:bg-red-50">
            <Trash2 className="w-3.5 h-3.5" />
          </button>
        </div>
      </div>

      {/* Items grid — also the drop zone */}
      <div
        ref={dropRef}
        onDragOver={e => { e.preventDefault(); onDragOver(); }}
        onDragLeave={e => {
          if (!dropRef.current?.contains(e.relatedTarget as Node)) onDragLeave();
        }}
        onDrop={e => { e.preventDefault(); e.stopPropagation(); onDrop(); }}
        className={`p-4 min-h-28 grid gap-3 ${GRID[section.columns]}`}
      >
        {section.items.map((item, idx) => {
          if (item.kind !== 'field') return null;
          return (
            <FieldWidget
              key={item.id}
              item={item}
              sectionColumns={section.columns}
              isSelected={selectedId === item.id}
              onSelect={() => onSelect(item.id)}
              onRemove={() => onItemAction(section.id, 'remove', item.id)}
              onMoveUp={() => onItemAction(section.id, 'moveUp', item.id)}
              onMoveDown={() => onItemAction(section.id, 'moveDown', item.id)}
              canMoveUp={idx > 0}
              canMoveDown={idx < section.items.length - 1}
              onDragStart={() => {/* canvas-item drag not yet impl */}}
            />
          );
        })}

        {/* Empty state / drop hint */}
        <div className={`${SPAN[section.columns]} flex items-center justify-center rounded-xl border-2 border-dashed py-5 transition-colors ${
          isDragOver ? 'border-brand-400 bg-brand-50' : 'border-slate-200'
        } ${section.items.length > 0 ? 'hidden' : 'flex'}`}>
          {isDragOver ? (
            <p className="text-sm text-brand-500 font-medium">Drop here</p>
          ) : (
            <div className="text-center text-slate-300">
              <Layers className="w-7 h-7 mx-auto mb-1" />
              <p className="text-xs">Drag fields here</p>
            </div>
          )}
        </div>

        {/* Drop zone append strip (visible when dragging) */}
        {section.items.length > 0 && isDragOver && (
          <div className={`${SPAN[section.columns]} border-2 border-dashed border-brand-400 bg-brand-50 rounded-xl py-3 flex items-center justify-center`}>
            <p className="text-xs text-brand-500 font-medium">+ Add here</p>
          </div>
        )}
      </div>
    </div>
  );
}

function PropertiesPanel({
  schema, selectedId, entity, setSchema,
}: {
  schema: PageSchema;
  selectedId: string | null;
  entity: ApiEntity;
  setSchema: (s: PageSchema) => void;
}) {
  // Find selected thing
  let selectedSection: PageSection | null = null;
  let selectedItem: PageFieldItem | null = null;
  for (const sec of schema.sections) {
    if (sec.id === selectedId) { selectedSection = sec; break; }
    const item = sec.items.find(i => i.id === selectedId);
    if (item?.kind === 'field') { selectedItem = item as PageFieldItem; selectedSection = sec; break; }
  }

  function patchItem(patch: Partial<PageFieldItem>) {
    if (!selectedItem || !selectedSection) return;
    setSchema({
      ...schema,
      sections: schema.sections.map(s =>
        s.id !== selectedSection!.id ? s : {
          ...s,
          items: s.items.map(i => i.id !== selectedItem!.id ? i : ({ ...i, ...patch } as PageFieldItem)),
        }
      ),
    });
  }

  function patchSection(patch: Partial<PageSection>) {
    if (!selectedSection) return;
    setSchema({
      ...schema,
      sections: schema.sections.map(s => s.id !== selectedSection!.id ? s : { ...s, ...patch }),
    });
  }

  const labelBase = 'block text-xs font-medium text-slate-500 mb-1';
  const inputBase = 'w-full rounded-lg border border-slate-200 px-2.5 py-1.5 text-sm text-slate-800 focus:outline-none focus:ring-2 focus:ring-brand-500/30 focus:border-brand-400';

  function Toggle({ label, value, onChange }: { label: string; value: boolean; onChange: (v: boolean) => void }) {
    return (
      <label className="flex items-center justify-between gap-3 cursor-pointer">
        <span className="text-sm text-slate-700">{label}</span>
        <button type="button" onClick={() => onChange(!value)}
          className={`relative w-9 h-5 rounded-full transition-colors shrink-0 ${value ? 'bg-brand-600' : 'bg-slate-200'}`}>
          <span className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full shadow transition-transform ${value ? 'translate-x-4' : ''}`} />
        </button>
      </label>
    );
  }

  // ── No selection → page properties ──────────────────────────────────────
  if (!selectedId || (!selectedItem && !selectedSection)) {
    return (
      <div className="h-full overflow-y-auto">
        <div className="px-4 py-3 border-b border-slate-100">
          <h2 className="text-xs font-semibold text-slate-500 uppercase tracking-wider flex items-center gap-1.5">
            <Settings2 className="w-3.5 h-3.5" /> Page Properties
          </h2>
        </div>
        <div className="p-4 space-y-4">
          <div>
            <label className={labelBase}>Page Title</label>
            <input className={inputBase} value={schema.title}
              onChange={e => setSchema({ ...schema, title: e.target.value })} />
          </div>
          <div>
            <label className={labelBase}>Page Name (internal)</label>
            <input className={inputBase} value={schema.name}
              onChange={e => setSchema({ ...schema, name: e.target.value })} />
          </div>
          <div className="text-xs text-slate-400 space-y-1 pt-2 border-t border-slate-100">
            <p>Entity: <span className="font-mono text-slate-600">{schema.entityName}</span></p>
            <p>ID: <span className="font-mono text-slate-600 break-all">{schema.id}</span></p>
            <p>v{schema.version} · saved {new Date(schema.updatedAt).toLocaleString()}</p>
          </div>
        </div>
      </div>
    );
  }

  // ── Section selected ─────────────────────────────────────────────────────
  if (selectedSection && !selectedItem) {
    return (
      <div className="h-full overflow-y-auto">
        <div className="px-4 py-3 border-b border-slate-100">
          <h2 className="text-xs font-semibold text-slate-500 uppercase tracking-wider flex items-center gap-1.5">
            <PanelLeft className="w-3.5 h-3.5" /> Section
          </h2>
        </div>
        <div className="p-4 space-y-4">
          <div>
            <label className={labelBase}>Title</label>
            <input className={inputBase} value={selectedSection.title}
              onChange={e => patchSection({ title: e.target.value })} />
          </div>
          <div>
            <label className={labelBase}>Columns</label>
            <div className="flex gap-2">
              {[1, 2, 3].map(c => (
                <button key={c} onClick={() => patchSection({ columns: c as 1|2|3 })}
                  className={`flex-1 py-1.5 text-sm rounded-lg border font-medium transition-colors ${
                    selectedSection!.columns === c
                      ? 'bg-brand-600 text-white border-brand-600'
                      : 'border-slate-200 text-slate-600 hover:border-slate-300'
                  }`}
                >{c} col</button>
              ))}
            </div>
          </div>
          <Toggle label="Collapsible" value={selectedSection.collapsible}
            onChange={v => patchSection({ collapsible: v })} />
        </div>
      </div>
    );
  }

  // ── Field item selected ──────────────────────────────────────────────────
  if (!selectedItem) return null;
  const availableTypes = DISPLAY_TYPES_FOR[selectedItem.fieldType] ?? ['text'];
  const otherFields = entity.fields.filter(f => !f.isPrimaryKey && f.name !== selectedItem!.fieldName);

  return (
    <div className="h-full overflow-y-auto">
      <div className="px-4 py-3 border-b border-slate-100">
        <h2 className="text-xs font-semibold text-slate-500 uppercase tracking-wider flex items-center gap-1.5">
          <Settings2 className="w-3.5 h-3.5" /> Field Properties
        </h2>
        <p className="text-xs text-slate-400 mt-0.5 font-mono">{selectedItem.fieldName}</p>
      </div>
      <div className="p-4 space-y-4">
        <div>
          <label className={labelBase}>Label</label>
          <input className={inputBase} value={selectedItem.label}
            onChange={e => patchItem({ label: e.target.value })} />
        </div>

        <div>
          <label className={labelBase}>Display Type</label>
          <select className={inputBase} value={selectedItem.displayType}
            onChange={e => patchItem({ displayType: e.target.value as DisplayType })}>
            {availableTypes.map(t => (
              <option key={t} value={t}>{DISPLAY_TYPE_LABEL[t]}</option>
            ))}
          </select>
        </div>

        <div>
          <label className={labelBase}>Placeholder</label>
          <input className={inputBase} value={selectedItem.placeholder}
            onChange={e => patchItem({ placeholder: e.target.value })} />
        </div>

        <div>
          <label className={labelBase}>Help Text</label>
          <input className={inputBase} value={selectedItem.helpText}
            onChange={e => patchItem({ helpText: e.target.value })} />
        </div>

        {(selectedItem.displayType === 'select' || selectedItem.displayType === 'radio') && (
          <div>
            <label className={labelBase}>Options (comma-separated)</label>
            <input className={inputBase}
              value={selectedItem.allowedValues?.join(', ') ?? ''}
              onChange={e => patchItem({ allowedValues: e.target.value.split(',').map(s => s.trim()).filter(Boolean) })}
              placeholder="Option A, Option B, Option C"
            />
          </div>
        )}

        <div>
          <label className={labelBase}>Column Span</label>
          <div className="flex gap-2">
            {[1, 2, 3].map(c => (
              <button key={c} onClick={() => patchItem({ colSpan: c as 1|2|3 })}
                className={`flex-1 py-1.5 text-sm rounded-lg border font-medium transition-colors ${
                  selectedItem!.colSpan === c
                    ? 'bg-brand-600 text-white border-brand-600'
                    : 'border-slate-200 text-slate-600 hover:border-slate-300'
                }`}
              >{c}</button>
            ))}
          </div>
        </div>

        <div className="space-y-3">
          <Toggle label="Required" value={selectedItem.required} onChange={v => patchItem({ required: v })} />
          <Toggle label="Read-only" value={selectedItem.readOnly} onChange={v => patchItem({ readOnly: v })} />
        </div>

        {/* Visibility condition */}
        <div className="pt-2 border-t border-slate-100">
          <div className="flex items-center justify-between mb-2">
            <label className={labelBase}>Visibility Condition</label>
            {selectedItem.visibility ? (
              <button className="text-xs text-red-500 hover:text-red-700"
                onClick={() => patchItem({ visibility: undefined })}>Remove</button>
            ) : (
              <button className="text-xs text-brand-600 hover:text-brand-800"
                onClick={() => patchItem({ visibility: { fieldName: otherFields[0]?.name ?? '', op: '=', value: '' } })}>
                + Add
              </button>
            )}
          </div>
          {selectedItem.visibility && (
            <div className="space-y-2">
              <select className={inputBase} value={selectedItem.visibility.fieldName}
                onChange={e => patchItem({ visibility: { ...selectedItem!.visibility!, fieldName: e.target.value } })}>
                {otherFields.map(f => <option key={f.id} value={f.name}>{f.displayName || f.name}</option>)}
              </select>
              <select className={inputBase} value={selectedItem.visibility.op}
                onChange={e => patchItem({ visibility: { ...selectedItem!.visibility!, op: e.target.value as '='|'!='|'empty'|'not-empty' } })}>
                <option value="=">equals</option>
                <option value="!=">not equals</option>
                <option value="empty">is empty</option>
                <option value="not-empty">is not empty</option>
              </select>
              {(selectedItem.visibility.op === '=' || selectedItem.visibility.op === '!=') && (
                <input className={inputBase} value={selectedItem.visibility.value}
                  onChange={e => patchItem({ visibility: { ...selectedItem!.visibility!, value: e.target.value } })}
                  placeholder="Value…"
                />
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

// ─── Main page ───────────────────────────────────────────────────────────────

export default function PageDesignerPage() {
  const { name, pageId } = useParams<{ name: string; pageId?: string }>();
  const navigate = useNavigate();

  const [entity, setEntity] = useState<ApiEntity | null>(null);
  const [schema, setSchema] = useState<PageSchema | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const [dragOverSectionId, setDragOverSectionId] = useState<string | null>(null);
  const dragRef = useRef<DragSource | null>(null);

  // Ids of fields already placed on the canvas
  const placedFieldIds = new Set(
    schema?.sections.flatMap(s => s.items.filter(i => i.kind === 'field').map(i => (i as PageFieldItem).fieldId)) ?? []
  );

  useEffect(() => {
    if (!name) return;
    let cancelled = false;
    async function load() {
      try {
        const ent = await metaApi.get(name!);
        if (cancelled) return;
        setEntity(ent);
        if (pageId) {
          const s = await getSchemaAsync(pageId);
          if (!cancelled) setSchema(s ?? makeBlankSchema(ent, 'Main Form'));
        } else {
          const existing = await listSchemasAsync(name!);
          if (cancelled) return;
          if (existing.length > 0) {
            const s = await getSchemaAsync(existing[0].id);
            if (!cancelled) setSchema(s ?? makeBlankSchema(ent, 'Main Form'));
          } else {
            if (!cancelled) setSchema(makeBlankSchema(ent, 'Main Form'));
          }
        }
      } catch (err) {
        if (!cancelled) setError(err instanceof Error ? err.message : 'Failed to load entity');
      } finally {
        if (!cancelled) setLoading(false);
      }
    }
    load();
    return () => { cancelled = true; };
  }, [name, pageId]);

  // ── Schema mutation helpers ────────────────────────────────────────────────

  function addFieldToSection(sectionId: string, field: ApiField) {
    if (!schema) return;
    const newItem: PageFieldItem = {
      id: uid(),
      kind: 'field',
      fieldId: field.id,
      fieldName: field.name,
      fieldType: field.typeName || field.type,
      displayType: defaultDisplayType(field.typeName || field.type),
      label: field.displayName || field.name,
      placeholder: '',
      helpText: '',
      required: !field.isNullable,
      readOnly: false,
      colSpan: 1,
      referenceEntityName: field.referenceEntityName ?? undefined,
    };
    setSchema({
      ...schema,
      sections: schema.sections.map(s =>
        s.id !== sectionId ? s : { ...s, items: [...s.items, newItem] }
      ),
    });
    setSelectedId(newItem.id);
  }

  function removeItem(sectionId: string, itemId: string) {
    if (!schema) return;
    setSchema({
      ...schema,
      sections: schema.sections.map(s =>
        s.id !== sectionId ? s : { ...s, items: s.items.filter(i => i.id !== itemId) }
      ),
    });
    if (selectedId === itemId) setSelectedId(null);
  }

  function moveItem(sectionId: string, itemId: string, dir: 'up' | 'down') {
    if (!schema) return;
    setSchema({
      ...schema,
      sections: schema.sections.map(s => {
        if (s.id !== sectionId) return s;
        const items = [...s.items];
        const i = items.findIndex(x => x.id === itemId);
        if (i < 0) return s;
        const j = dir === 'up' ? i - 1 : i + 1;
        if (j < 0 || j >= items.length) return s;
        [items[i], items[j]] = [items[j], items[i]];
        return { ...s, items };
      }),
    });
  }

  function sectionAction(sectionId: string, action: 'remove' | 'moveUp' | 'moveDown' | 'update', data?: Partial<PageSection>) {
    if (!schema) return;
    if (action === 'remove') {
      setSchema({ ...schema, sections: schema.sections.filter(s => s.id !== sectionId) });
      if (selectedId === sectionId) setSelectedId(null);
    } else if (action === 'update' && data) {
      setSchema({ ...schema, sections: schema.sections.map(s => s.id !== sectionId ? s : { ...s, ...data }) });
    } else if (action === 'moveUp' || action === 'moveDown') {
      const secs = [...schema.sections];
      const i = secs.findIndex(s => s.id === sectionId);
      const j = action === 'moveUp' ? i - 1 : i + 1;
      if (j >= 0 && j < secs.length) {
        [secs[i], secs[j]] = [secs[j], secs[i]];
        setSchema({ ...schema, sections: secs });
      }
    }
  }

  function addSection() {
    if (!schema) return;
    const n = newSection(schema.sections.length + 1);
    setSchema({ ...schema, sections: [...schema.sections, n] });
    setSelectedId(n.id);
  }

  // ── Drag handlers ──────────────────────────────────────────────────────────

  function handlePaletteDragStart(field: ApiField) {
    dragRef.current = { from: 'palette', field };
  }

  function handleSectionDrop(sectionId: string) {
    const drag = dragRef.current;
    if (!drag || drag.from !== 'palette' || !entity) return;
    addFieldToSection(sectionId, drag.field);
    dragRef.current = null;
    setDragOverSectionId(null);
  }

  // ── Save / export / import ─────────────────────────────────────────────────

  async function handleSave() {
    if (!schema) return;
    try {
      const saved_ = await saveSchemaAsync(schema);
      setSchema(saved_);
      // Navigate to the canonical URL once we have a server-assigned ID
      if (!pageId || pageId !== saved_.id) {
        navigate(`/entities/${name}/designer/${saved_.id}`, { replace: true });
      }
      setSaved(true);
      setTimeout(() => setSaved(false), 2500);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    }
  }

  async function handleExport() {
    if (!schema) return;
    try {
      const saved_ = await saveSchemaAsync(schema);
      setSchema(saved_);
      exportSchema(saved_);
    } catch {
      exportSchema(schema);
    }
  }

  async function handleImport(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0];
    if (!file) return;
    try {
      const imported = await importSchemaFromFile(file);
      setSchema(imported);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Import failed');
    }
    e.target.value = '';
  }

  // ── Render ─────────────────────────────────────────────────────────────────

  if (loading) {
    return (
      <div className="flex items-center justify-center h-screen bg-slate-50">
        <RefreshCw className="w-6 h-6 text-brand-500 animate-spin" />
      </div>
    );
  }

  if (error || !entity || !schema) {
    return (
      <div className="flex flex-col items-center justify-center h-screen bg-slate-50 p-8 text-center">
        <AlertCircle className="w-8 h-8 text-red-400 mb-3" />
        <p className="text-sm text-slate-600">{error ?? 'Failed to load'}</p>
        <button className="btn-secondary mt-4 text-sm" onClick={() => navigate(-1)}>Go Back</button>
      </div>
    );
  }

  const editableFields = entity.fields
    .filter(f => !f.isPrimaryKey)
    .sort((a, b) => a.displayOrder - b.displayOrder);

  return (
    <div className="flex flex-col h-screen overflow-hidden bg-slate-100">
      {/* Top bar */}
      <header className="bg-white border-b border-slate-200 px-4 py-2.5 flex items-center gap-3 shrink-0 z-20">
        <button onClick={() => navigate(`/entities/${name}/records`)}
          className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
          <ArrowLeft className="w-4 h-4" />
        </button>
        <div className="h-5 w-px bg-slate-200" />
        <div className="flex items-center gap-2 min-w-0">
          <span className="text-xs text-slate-400">{entity.displayName || name} /</span>
          <input
            className="text-sm font-semibold text-slate-800 bg-transparent focus:outline-none focus:bg-white focus:ring-2 focus:ring-brand-500/30 rounded px-1.5 py-0.5"
            value={schema.title}
            onChange={e => setSchema({ ...schema, title: e.target.value })}
          />
        </div>
        <div className="flex-1" />
        <label className="btn-secondary text-xs gap-1.5 cursor-pointer">
          <Upload className="w-3.5 h-3.5" /> Import
          <input type="file" accept=".json" className="hidden" onChange={handleImport} />
        </label>
        <button onClick={handleExport} className="btn-secondary text-xs gap-1.5">
          <Download className="w-3.5 h-3.5" /> Export
        </button>
        <button
          onClick={() => navigate(`/entities/${name}/records/new`)}
          className="btn-secondary text-xs gap-1.5"
        >
          <Play className="w-3.5 h-3.5" /> Preview
        </button>
        <button onClick={handleSave} className="btn-primary text-xs gap-1.5">
          {saved ? <CheckCircle2 className="w-3.5 h-3.5" /> : <Save className="w-3.5 h-3.5" />}
          {saved ? 'Saved!' : 'Publish'}
        </button>
      </header>

      {/* Three-panel layout */}
      <div className="flex flex-1 overflow-hidden">

        {/* ── LEFT: Field Palette ─────────────────────────────────────────── */}
        <aside className="w-56 shrink-0 bg-white border-r border-slate-200 flex flex-col overflow-hidden">
          <div className="px-3 py-2.5 border-b border-slate-100">
            <p className="text-xs font-semibold text-slate-500 uppercase tracking-wider">Fields</p>
            <p className="text-xs text-slate-400 mt-0.5">{entity.displayName || name}</p>
          </div>
          <div className="flex-1 overflow-y-auto py-2">
            {editableFields.map(field => {
              const placed = placedFieldIds.has(field.id);
              return (
                <div
                  key={field.id}
                  draggable={!placed}
                  onDragStart={() => !placed && handlePaletteDragStart(field)}
                  className={`group mx-2 mb-1 flex items-center gap-2 px-2.5 py-2 rounded-lg border transition-all ${
                    placed
                      ? 'border-slate-100 bg-slate-50 opacity-40 cursor-not-allowed'
                      : 'border-slate-200 bg-white hover:border-brand-300 hover:bg-brand-50 cursor-grab active:cursor-grabbing'
                  }`}
                >
                  <GripVertical className={`w-3.5 h-3.5 shrink-0 ${placed ? 'text-slate-200' : 'text-slate-300 group-hover:text-brand-400'}`} />
                  <div className="flex-1 min-w-0">
                    <p className="text-xs font-medium text-slate-700 truncate">{field.displayName || field.name}</p>
                    <span className={`text-xs px-1 py-0.5 rounded font-medium ${TYPE_BADGE[field.typeName] ?? 'bg-slate-100 text-slate-600'}`}>
                      {field.typeName}
                    </span>
                  </div>
                  {placed && <Eye className="w-3 h-3 text-slate-300 shrink-0" />}
                </div>
              );
            })}

            {editableFields.length === 0 && (
              <p className="text-xs text-slate-400 text-center py-6 px-3">
                No editable fields. Add fields to this entity first.
              </p>
            )}

            {/* Spacer option */}
            <div className="mx-2 mt-3 border-t border-slate-100 pt-2">
              <p className="text-xs text-slate-400 mb-1.5 px-0.5">Layout</p>
            </div>
          </div>
        </aside>

        {/* ── CENTER: Canvas ──────────────────────────────────────────────── */}
        <main
          className="flex-1 overflow-y-auto p-6"
          onClick={() => setSelectedId(null)}
        >
          <div className="max-w-3xl mx-auto space-y-4">
            {/* Page title display */}
            <div className="bg-white rounded-2xl border border-slate-200 px-6 py-4">
              <h1 className="text-lg font-bold text-slate-800">{schema.title}</h1>
              <p className="text-xs text-slate-400 mt-0.5">{entity.displayName || name} · {schema.sections.reduce((n, s) => n + s.items.length, 0)} fields</p>
            </div>

            {/* Sections */}
            {schema.sections.map((section, idx) => (
              <SectionBlock
                key={section.id}
                section={section}
                selectedId={selectedId}
                isDragOver={dragOverSectionId === section.id}
                onSelect={id => setSelectedId(id)}
                onSelectSection={id => setSelectedId(id)}
                onDragOver={() => setDragOverSectionId(section.id)}
                onDragLeave={() => setDragOverSectionId(null)}
                onDrop={() => handleSectionDrop(section.id)}
                onSectionAction={(action, data) => sectionAction(section.id, action, data)}
                onItemAction={(sId, action, itemId) => {
                  if (action === 'remove') removeItem(sId, itemId);
                  else moveItem(sId, itemId, action === 'moveUp' ? 'up' : 'down');
                }}
                sectionIndex={idx}
                sectionCount={schema.sections.length}
              />
            ))}

            {/* Add Section */}
            <button
              onClick={e => { e.stopPropagation(); addSection(); }}
              className="w-full py-3 rounded-2xl border-2 border-dashed border-slate-200 text-slate-400 hover:border-brand-300 hover:text-brand-500 hover:bg-brand-50 transition-colors flex items-center justify-center gap-2 text-sm"
            >
              <Plus className="w-4 h-4" /> Add Section
            </button>
          </div>
        </main>

        {/* ── RIGHT: Properties Panel ─────────────────────────────────────── */}
        <aside className="w-72 shrink-0 bg-white border-l border-slate-200 overflow-hidden flex flex-col">
          <PropertiesPanel
            schema={schema}
            selectedId={selectedId}
            entity={entity}
            setSchema={setSchema}
          />
        </aside>
      </div>
    </div>
  );
}
