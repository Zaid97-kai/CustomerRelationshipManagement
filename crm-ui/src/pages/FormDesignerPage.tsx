import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Save, RefreshCw, AlertCircle, Eye, EyeOff,
  GripVertical, ChevronUp, ChevronDown, CheckCircle2,
} from 'lucide-react';
import { metaApi } from '../api/meta';
import type { ApiEntity, ApiField } from '../types/api';
import FieldInput from '../components/Records/FieldInput';

export interface FieldLayout {
  fieldId: string;
  visible: boolean;
  label: string;
  order: number;
}

function layoutKey(entityName: string) {
  return `crm_form_layout_${entityName}`;
}

export function loadLayout(entity: ApiEntity): FieldLayout[] {
  const stored = localStorage.getItem(layoutKey(entity.name));
  if (stored) {
    try {
      const parsed: FieldLayout[] = JSON.parse(stored);
      // Merge: add new fields, remove deleted ones
      const merged = entity.fields
        .filter(f => !f.isPrimaryKey)
        .map(f => {
          const existing = parsed.find(l => l.fieldId === f.id);
          return existing ?? { fieldId: f.id, visible: true, label: f.displayName || f.name, order: f.displayOrder };
        });
      merged.sort((a, b) => a.order - b.order);
      return merged;
    } catch {
      // fall through
    }
  }
  return entity.fields
    .filter(f => !f.isPrimaryKey)
    .sort((a, b) => a.displayOrder - b.displayOrder)
    .map((f, i) => ({ fieldId: f.id, visible: true, label: f.displayName || f.name, order: i }));
}

function saveLayout(entityName: string, layout: FieldLayout[]) {
  localStorage.setItem(layoutKey(entityName), JSON.stringify(layout));
}

export default function FormDesignerPage() {
  const { name } = useParams<{ name: string }>();
  const navigate = useNavigate();

  const [entity, setEntity] = useState<ApiEntity | null>(null);
  const [layout, setLayout] = useState<FieldLayout[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);

  useEffect(() => {
    if (!name) return;
    metaApi.get(name)
      .then(ent => {
        setEntity(ent);
        setLayout(loadLayout(ent));
      })
      .catch(err => setError(err instanceof Error ? err.message : 'Failed to load'))
      .finally(() => setLoading(false));
  }, [name]);

  function getField(fieldId: string): ApiField | undefined {
    return entity?.fields.find(f => f.id === fieldId);
  }

  function moveUp(index: number) {
    if (index === 0) return;
    setLayout(prev => {
      const next = [...prev];
      [next[index - 1], next[index]] = [next[index], next[index - 1]];
      return next.map((item, i) => ({ ...item, order: i }));
    });
  }

  function moveDown(index: number) {
    setLayout(prev => {
      if (index >= prev.length - 1) return prev;
      const next = [...prev];
      [next[index], next[index + 1]] = [next[index + 1], next[index]];
      return next.map((item, i) => ({ ...item, order: i }));
    });
  }

  function toggleVisible(fieldId: string) {
    setLayout(prev => prev.map(l => l.fieldId === fieldId ? { ...l, visible: !l.visible } : l));
  }

  function setLabel(fieldId: string, label: string) {
    setLayout(prev => prev.map(l => l.fieldId === fieldId ? { ...l, label } : l));
  }

  function handleSave() {
    if (!name) return;
    saveLayout(name, layout);
    setSaved(true);
    setTimeout(() => setSaved(false), 2500);
  }

  if (loading) {
    return (
      <div className="flex items-center justify-center h-screen bg-slate-50">
        <RefreshCw className="w-6 h-6 text-brand-500 animate-spin" />
      </div>
    );
  }

  if (error || !entity) {
    return (
      <div className="flex flex-col items-center justify-center h-screen bg-slate-50 p-8 text-center">
        <AlertCircle className="w-8 h-8 text-red-400 mb-3" />
        <p className="text-sm text-slate-600">{error ?? 'Entity not found'}</p>
        <button className="btn-secondary mt-4 text-sm" onClick={() => navigate(-1)}>Go Back</button>
      </div>
    );
  }

  const visibleFields = layout
    .filter(l => l.visible)
    .map(l => getField(l.fieldId))
    .filter((f): f is ApiField => Boolean(f));

  return (
    <div className="flex h-screen overflow-hidden bg-slate-50">
      {/* Left: designer panel */}
      <div className="w-80 shrink-0 flex flex-col bg-white border-r border-slate-200 overflow-hidden">
        {/* Header */}
        <div className="px-4 py-3 border-b border-slate-200 flex items-center gap-3">
          <button
            onClick={() => navigate(`/entities/${name}/records`)}
            className="p-1 rounded text-slate-400 hover:text-slate-700 hover:bg-slate-100"
          >
            <ArrowLeft className="w-4 h-4" />
          </button>
          <div className="flex-1 min-w-0">
            <h1 className="text-sm font-semibold text-slate-800 truncate">Form Designer</h1>
            <p className="text-xs text-slate-400 truncate">{entity.displayName || name}</p>
          </div>
          <button onClick={handleSave} className="btn-primary text-xs gap-1 shrink-0">
            {saved ? <CheckCircle2 className="w-3.5 h-3.5" /> : <Save className="w-3.5 h-3.5" />}
            {saved ? 'Saved' : 'Save'}
          </button>
        </div>

        <p className="px-4 py-2.5 text-xs text-slate-400 border-b border-slate-100">
          Drag fields to reorder · Toggle visibility · Customize labels
        </p>

        {/* Field list */}
        <div className="flex-1 overflow-y-auto py-2">
          {layout.map((item, index) => {
            const field = getField(item.fieldId);
            if (!field) return null;
            return (
              <div
                key={item.fieldId}
                className={`group mx-2 mb-1 rounded-lg border transition-colors ${
                  item.visible
                    ? 'bg-white border-slate-200'
                    : 'bg-slate-50 border-slate-100 opacity-60'
                }`}
              >
                <div className="flex items-center gap-2 px-2 py-2">
                  <GripVertical className="w-3.5 h-3.5 text-slate-300 shrink-0" />
                  <div className="flex-1 min-w-0">
                    <input
                      className="w-full text-xs font-medium text-slate-700 bg-transparent focus:outline-none focus:bg-slate-50 rounded px-1 -mx-1"
                      value={item.label}
                      onChange={e => setLabel(item.fieldId, e.target.value)}
                      placeholder={field.name}
                    />
                    <p className="text-xs text-slate-400 font-mono px-1">{field.typeName}</p>
                  </div>
                  <div className="flex items-center gap-0.5 shrink-0">
                    <button
                      onClick={() => moveUp(index)}
                      disabled={index === 0}
                      className="p-1 rounded text-slate-300 hover:text-slate-600 disabled:opacity-20"
                    >
                      <ChevronUp className="w-3.5 h-3.5" />
                    </button>
                    <button
                      onClick={() => moveDown(index)}
                      disabled={index === layout.length - 1}
                      className="p-1 rounded text-slate-300 hover:text-slate-600 disabled:opacity-20"
                    >
                      <ChevronDown className="w-3.5 h-3.5" />
                    </button>
                    <button
                      onClick={() => toggleVisible(item.fieldId)}
                      className={`p-1 rounded ${item.visible ? 'text-brand-500 hover:text-brand-700' : 'text-slate-300 hover:text-slate-500'}`}
                      title={item.visible ? 'Hide field' : 'Show field'}
                    >
                      {item.visible ? <Eye className="w-3.5 h-3.5" /> : <EyeOff className="w-3.5 h-3.5" />}
                    </button>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      </div>

      {/* Right: live preview */}
      <div className="flex-1 overflow-y-auto">
        <div className="max-w-xl mx-auto py-10 px-6">
          <div className="bg-white rounded-2xl shadow-sm border border-slate-200 overflow-hidden">
            <div className="px-6 py-4 border-b border-slate-100">
              <h2 className="text-base font-semibold text-slate-800">
                New {entity.displayName || entity.name}
              </h2>
              <p className="text-xs text-slate-400 mt-0.5">Form preview · fields are read-only</p>
            </div>
            <div className="px-6 py-5 space-y-5">
              {visibleFields.length === 0 ? (
                <p className="text-sm text-slate-400 text-center py-6">
                  No visible fields — enable fields in the panel on the left.
                </p>
              ) : (
                visibleFields.map(field => {
                  const layoutItem = layout.find(l => l.fieldId === field.id);
                  const labelledField = layoutItem
                    ? { ...field, displayName: layoutItem.label }
                    : field;
                  return (
                    <FieldInput
                      key={field.id}
                      field={labelledField}
                      value=""
                      onChange={() => {}}
                      readOnly
                    />
                  );
                })
              )}
            </div>
            <div className="px-6 py-4 bg-slate-50 border-t border-slate-100 flex justify-end">
              <div className="btn-primary text-sm opacity-60 cursor-default pointer-events-none gap-2">
                <Save className="w-4 h-4" />
                Create Record
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
