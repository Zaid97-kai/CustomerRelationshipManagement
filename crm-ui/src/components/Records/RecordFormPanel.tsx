import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Save, RefreshCw, AlertCircle, CheckCircle2,
  Palette, ChevronDown, ChevronRight,
} from 'lucide-react';
import { metaApi } from '../../api/meta';
import { dataApi } from '../../api/data';
import { getDefaultSchemaAsync } from '../../lib/schemaStorage';
import ReferenceSelect from './ReferenceSelect';
import type { ApiEntity } from '../../types/api';
import type { PageSchema, PageSection, PageFieldItem, DisplayType } from '../../types/pageSchema';

function enrichSchema(schema: PageSchema, entity: ApiEntity): PageSchema {
  const byName = new Map(entity.fields.map(f => [f.name, f]));
  return {
    ...schema,
    sections: schema.sections.map(sec => ({
      ...sec,
      items: sec.items.map(item => {
        if (item.kind !== 'field') return item;
        const fi = item as PageFieldItem;
        const ef = byName.get(fi.fieldName);
        if (!ef || (!ef.isForeignKey && !ef.referenceEntityName)) return fi;
        return {
          ...fi,
          referenceEntityName: fi.referenceEntityName ?? ef.referenceEntityName ?? undefined,
          displayType: fi.referenceEntityName ?? ef.referenceEntityName ? 'lookup' : fi.displayType,
        };
      }),
    })),
  };
}

// ─── Field renderer (copied from DynamicRecordPage) ──────────────────────────

function DynamicInput({
  item, value, onChange,
}: {
  item: PageFieldItem;
  value: unknown;
  onChange: (v: unknown) => void;
}) {
  const str = value === null || value === undefined ? '' : String(value);
  const base =
    'w-full rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800 ' +
    'focus:outline-none focus:ring-2 focus:ring-brand-500/30 focus:border-brand-400 ' +
    'disabled:bg-slate-50 disabled:text-slate-400 placeholder:text-slate-300';

  if (item.readOnly) {
    return (
      <div className="w-full rounded-lg border border-slate-100 bg-slate-50 px-3 py-2 text-sm text-slate-500 min-h-9">
        {str || <span className="text-slate-300">—</span>}
      </div>
    );
  }

  switch (item.displayType as DisplayType) {
    case 'textarea': return <textarea rows={3} className={`${base} resize-y`} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder} required={item.required} />;
    case 'code':     return <textarea rows={5} className={`${base} resize-y font-mono text-xs`} value={str} onChange={e => onChange(e.target.value)} placeholder="{}" required={item.required} />;
    case 'password': return <input type="password" className={base} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder} required={item.required} />;
    case 'number':   return <input type="number" className={base} value={str} onChange={e => onChange(e.target.value === '' ? '' : Number(e.target.value))} placeholder={item.placeholder || '0'} required={item.required} />;
    case 'toggle':
      return (
        <div className="flex items-center gap-3 pt-1">
          <button type="button" onClick={() => onChange(!value)} className={`relative w-10 h-5 rounded-full transition-colors ${value ? 'bg-brand-600' : 'bg-slate-200'}`}>
            <span className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full shadow transition-transform ${value ? 'translate-x-5' : ''}`} />
          </button>
          <span className="text-sm text-slate-600">{value ? 'Yes' : 'No'}</span>
        </div>
      );
    case 'checkbox':
      return (
        <label className="flex items-center gap-2 pt-1 cursor-pointer">
          <input type="checkbox" checked={Boolean(value)} onChange={e => onChange(e.target.checked)} className="w-4 h-4 accent-brand-600 rounded" />
          <span className="text-sm text-slate-700">{item.label}</span>
        </label>
      );
    case 'date':     return <input type="date" className={base} value={str.slice(0, 10)} onChange={e => onChange(e.target.value)} required={item.required} />;
    case 'datetime': return <input type="datetime-local" className={base} value={str.slice(0, 16)} onChange={e => onChange(e.target.value)} required={item.required} />;
    case 'time':     return <input type="time" className={base} value={str} onChange={e => onChange(e.target.value)} required={item.required} />;
    case 'email':    return <input type="email" className={base} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder || 'user@example.com'} required={item.required} />;
    case 'url':      return <input type="url" className={base} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder || 'https://…'} required={item.required} />;
    case 'phone':    return <input type="tel" className={base} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder || '+7 (999) 000-00-00'} required={item.required} />;
    case 'color':
      return (
        <div className="flex items-center gap-2">
          <input type="color" className="w-9 h-9 rounded border border-slate-200 p-0.5 cursor-pointer" value={str || '#6366f1'} onChange={e => onChange(e.target.value)} />
          <input type="text" className={base} value={str} onChange={e => onChange(e.target.value)} placeholder="#6366f1" maxLength={7} />
        </div>
      );
    case 'select':
      return (
        <select className={base} value={str} onChange={e => onChange(e.target.value)} required={item.required}>
          <option value="">— select —</option>
          {(item.allowedValues ?? []).map(v => <option key={v} value={v}>{v}</option>)}
        </select>
      );
    case 'radio':
      return (
        <div className="flex flex-wrap gap-3 pt-1">
          {(item.allowedValues ?? []).map(v => (
            <label key={v} className="flex items-center gap-1.5 cursor-pointer">
              <input type="radio" name={item.id} value={v} checked={str === v} onChange={() => onChange(v)} className="accent-brand-600" />
              <span className="text-sm text-slate-700">{v}</span>
            </label>
          ))}
        </div>
      );
    case 'lookup':
      if (item.referenceEntityName) {
        return (
          <ReferenceSelect
            referenceEntityName={item.referenceEntityName}
            value={value}
            onChange={onChange}
            required={item.required}
          />
        );
      }
      return <input type="text" className={`${base} font-mono`} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder || 'Enter ID…'} required={item.required} />;
    default:
      return <input type="text" className={base} value={str} onChange={e => onChange(e.target.value)} placeholder={item.placeholder || `Enter ${item.label.toLowerCase()}…`} required={item.required} />;
  }
}

// ─── Section renderer ────────────────────────────────────────────────────────

const GRID: Record<number, string> = { 1: 'grid-cols-1', 2: 'grid-cols-2', 3: 'grid-cols-3' };
const SPAN: Record<number, string> = { 1: 'col-span-1', 2: 'col-span-2', 3: 'col-span-3' };

function SectionRenderer({ section, values, onChange }: {
  section: PageSection;
  values: Record<string, unknown>;
  onChange: (name: string, value: unknown) => void;
}) {
  const [collapsed, setCollapsed] = useState(false);

  function isVisible(item: PageFieldItem): boolean {
    const cond = item.visibility;
    if (!cond) return true;
    const val = String(values[cond.fieldName] ?? '');
    if (cond.op === '=') return val === cond.value;
    if (cond.op === '!=') return val !== cond.value;
    if (cond.op === 'empty') return !val;
    if (cond.op === 'not-empty') return Boolean(val);
    return true;
  }

  return (
    <div className="bg-white rounded-2xl border border-slate-200 overflow-hidden">
      <button
        type="button"
        onClick={() => section.collapsible && setCollapsed(c => !c)}
        className={`w-full flex items-center gap-3 px-6 py-3.5 border-b border-slate-100 text-left ${section.collapsible ? 'hover:bg-slate-50 cursor-pointer' : 'cursor-default'}`}
      >
        {section.collapsible && (collapsed
          ? <ChevronRight className="w-4 h-4 text-slate-400 shrink-0" />
          : <ChevronDown className="w-4 h-4 text-slate-400 shrink-0" />
        )}
        <h2 className="text-sm font-semibold text-slate-700">{section.title}</h2>
      </button>

      {!collapsed && (
        <div className={`px-6 py-5 grid gap-x-6 gap-y-4 ${GRID[section.columns]}`}>
          {section.items.map(item => {
            if (item.kind !== 'field') return null;
            const fieldItem = item as PageFieldItem;
            if (!isVisible(fieldItem)) return null;
            return (
              <div key={fieldItem.id} className={SPAN[Math.min(fieldItem.colSpan, section.columns)]}>
                {fieldItem.displayType !== 'checkbox' && (
                  <label className="block text-sm font-medium text-slate-700 mb-1.5">
                    {fieldItem.label}
                    {fieldItem.required && <span className="text-red-500 ml-0.5">*</span>}
                  </label>
                )}
                <DynamicInput
                  item={fieldItem}
                  value={values[fieldItem.fieldName] ?? ''}
                  onChange={v => onChange(fieldItem.fieldName, v)}
                />
                {fieldItem.helpText && <p className="mt-1 text-xs text-slate-400">{fieldItem.helpText}</p>}
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}

// ─── Panel ───────────────────────────────────────────────────────────────────

interface Props {
  entityName: string;
  recordId?: string;
  /** Called after a successful save or when Back is pressed */
  onBack: () => void;
}

export default function RecordFormPanel({ entityName, recordId, onBack }: Props) {
  const navigate = useNavigate();
  const isEdit = Boolean(recordId);

  const [entity, setEntity] = useState<ApiEntity | null>(null);
  const [schema, setSchema] = useState<PageSchema | null>(null);
  const [values, setValues] = useState<Record<string, unknown>>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  useEffect(() => {
    let cancelled = false;
    async function load() {
      setLoading(true);
      setValues({});
      setSuccess(false);
      setError(null);
      try {
        const [ent, existingRecord, s] = await Promise.all([
          metaApi.get(entityName),
          isEdit && recordId ? dataApi.getById(entityName, recordId) : Promise.resolve(null),
          getDefaultSchemaAsync(entityName),
        ]);
        if (cancelled) return;
        setEntity(ent);
        setSchema(s ? enrichSchema(s, ent) : null);
        if (existingRecord) {
          const initial: Record<string, unknown> = {};
          ent.fields.filter(f => !f.isPrimaryKey).forEach(f => {
            initial[f.name] = existingRecord[f.name] ?? existingRecord[f.columnName] ?? '';
          });
          setValues(initial);
        }
      } catch (err) {
        if (!cancelled) setError(err instanceof Error ? err.message : 'Failed to load');
      } finally {
        if (!cancelled) setLoading(false);
      }
    }
    load();
    return () => { cancelled = true; };
  }, [entityName, recordId, isEdit]);

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      const payload: Record<string, unknown> = {};
      Object.entries(values).forEach(([k, v]) => { payload[k] = v === '' ? null : v; });
      if (isEdit && recordId) {
        await dataApi.update(entityName, recordId, payload);
      } else {
        await dataApi.create(entityName, payload);
      }
      setSuccess(true);
      setTimeout(onBack, 1200);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(false);
    }
  }

  const sectionsToRender: PageSection[] = schema?.sections ?? (entity ? [{
    id: 'auto',
    title: entity.displayName || entity.name,
    collapsible: false,
    columns: 2,
    items: entity.fields
      .filter(f => !f.isPrimaryKey)
      .sort((a, b) => a.displayOrder - b.displayOrder)
      .map((f): PageFieldItem => ({
        id: f.id, kind: 'field', fieldId: f.id, fieldName: f.name,
        fieldType: f.typeName || f.type,
        displayType: f.isForeignKey && f.referenceEntityName ? 'lookup' : 'text',
        label: f.displayName || f.name, placeholder: '', helpText: '',
        required: !f.isNullable, readOnly: false, colSpan: 1,
        referenceEntityName: f.referenceEntityName ?? undefined,
      })),
  }] : []);

  const title = schema?.title ?? `${isEdit ? 'Edit' : 'New'} ${entity?.displayName || entityName}`;

  if (loading) {
    return (
      <div className="flex items-center justify-center h-64">
        <RefreshCw className="w-6 h-6 text-brand-500 animate-spin" />
      </div>
    );
  }

  if (!entity) {
    return (
      <div className="flex flex-col items-center justify-center h-64 text-center">
        <AlertCircle className="w-8 h-8 text-red-400 mb-3" />
        <p className="text-sm text-slate-600">{error ?? 'Entity not found'}</p>
        <button className="btn-secondary mt-4 text-sm" onClick={onBack}>Go Back</button>
      </div>
    );
  }

  return (
    <div className="flex flex-col h-full">
      {/* Panel header */}
      <div className="flex items-center gap-3 mb-6">
        <button onClick={onBack} className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
          <ArrowLeft className="w-4 h-4" />
        </button>
        <div>
          <h1 className="text-xl font-bold text-slate-800">{title}</h1>
          <p className="text-xs text-slate-400 mt-0.5">
            {isEdit ? `Editing record ${recordId?.slice(0, 8)}…` : 'Fill in the fields below to create a new record'}
          </p>
        </div>
        <div className="flex-1" />
        {!schema && (
          <button onClick={() => navigate(`/entities/${entityName}/designer`)} className="btn-secondary text-xs gap-1.5">
            <Palette className="w-3.5 h-3.5" /> Design form
          </button>
        )}
        <button type="submit" form="record-form-panel" disabled={saving || success} className="btn-primary text-sm gap-2">
          {saving ? <RefreshCw className="w-4 h-4 animate-spin" />
            : success ? <CheckCircle2 className="w-4 h-4" />
            : <Save className="w-4 h-4" />}
          {saving ? 'Saving…' : success ? 'Saved!' : isEdit ? 'Save Changes' : 'Create Record'}
        </button>
      </div>

      {/* Alerts */}
      {error && (
        <div className="flex items-center gap-2 bg-red-50 border border-red-200 text-red-700 rounded-xl px-4 py-3 text-sm mb-4">
          <AlertCircle className="w-4 h-4 shrink-0" />{error}
        </div>
      )}
      {success && (
        <div className="flex items-center gap-2 bg-emerald-50 border border-emerald-200 text-emerald-700 rounded-xl px-4 py-3 text-sm mb-4">
          <CheckCircle2 className="w-4 h-4 shrink-0" />
          Record {isEdit ? 'updated' : 'created'} successfully. Returning…
        </div>
      )}

      {/* Form */}
      <form id="record-form-panel" onSubmit={handleSubmit} className="space-y-4 max-w-3xl">
        {sectionsToRender.map(section => (
          <SectionRenderer key={section.id} section={section} values={values} onChange={(n, v) => setValues(p => ({ ...p, [n]: v }))} />
        ))}
      </form>
    </div>
  );
}
