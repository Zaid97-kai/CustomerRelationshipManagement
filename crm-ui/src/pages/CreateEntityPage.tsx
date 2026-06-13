import { useState, FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Plus, Trash2, Key, ChevronDown,
  Info, Layers, AlertCircle, CheckCircle2,
} from 'lucide-react';
import { metaApi } from '../api/meta';
import type { ApiFieldType, CreateFieldPayload } from '../types/api';

// All types the server supports
const FIELD_TYPES: ApiFieldType[] = [
  'String', 'Int', 'Long', 'Decimal', 'Bool',
  'DateTime', 'Date', 'Time', 'Guid', 'Json',
  'Money', 'Email', 'Url', 'Phone', 'Color', 'Enum', 'Binary',
];

// Types that need extra options
const NEEDS_LENGTH  = new Set<ApiFieldType>(['String']);
const NEEDS_DECIMAL = new Set<ApiFieldType>(['Decimal', 'Money']);
const NEEDS_ENUM    = new Set<ApiFieldType>(['Enum']);

interface FieldForm {
  id: string;
  name: string;
  columnName: string;
  type: ApiFieldType;
  isNullable: boolean;
  isUnique: boolean;
  isIndexed: boolean;
  maxLength: string;
  precision: string;
  scale: string;
  defaultValue: string;
  allowedValues: string;
  description: string;
}

function toSnakeCase(s: string) {
  return s
    .replace(/([A-Z])/g, '_$1')
    .replace(/\s+/g, '_')
    .replace(/[^a-zA-Z0-9_]/g, '')
    .replace(/^_/, '')
    .toLowerCase();
}

function newField(): FieldForm {
  return {
    id: crypto.randomUUID(),
    name: '',
    columnName: '',
    type: 'String',
    isNullable: true,
    isUnique: false,
    isIndexed: false,
    maxLength: '',
    precision: '',
    scale: '',
    defaultValue: '',
    allowedValues: '',
    description: '',
  };
}

type Step = 'info' | 'fields' | 'review';

export default function CreateEntityPage() {
  const navigate = useNavigate();
  const [step, setStep] = useState<Step>('info');

  // Entity metadata
  const [name, setName]               = useState('');
  const [displayName, setDisplayName] = useState('');
  const [tableName, setTableName]     = useState('');
  const [description, setDescription] = useState('');
  const [enableSoftDelete, setEnableSoftDelete] = useState(true);
  const [enableAudit, setEnableAudit]           = useState(true);

  // Fields
  const [fields, setFields] = useState<FieldForm[]>([newField()]);

  // Submit state
  const [submitting, setSubmitting]     = useState(false);
  const [submitError, setSubmitError]   = useState('');
  const [submitSuccess, setSubmitSuccess] = useState(false);

  const autoTable = toSnakeCase(name) + 's';

  function handleNameChange(v: string) {
    setName(v);
    if (!displayName || displayName === name) setDisplayName(v);
    if (!tableName || tableName === autoTable) setTableName(toSnakeCase(v) + 's');
  }

  function updateField(id: string, patch: Partial<FieldForm>) {
    setFields(prev =>
      prev.map(f => {
        if (f.id !== id) return f;
        const next = { ...f, ...patch };
        if ('name' in patch && (!f.columnName || f.columnName === toSnakeCase(f.name))) {
          next.columnName = toSnakeCase(next.name);
        }
        return next;
      }),
    );
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSubmitting(true);
    setSubmitError('');

    try {
      const payload = {
        name,
        tableName,
        displayName: displayName || name,
        description: description || undefined,
        enableSoftDelete,
        enableAudit,
        fields: fields
          .filter(f => f.name.trim())
          .map((f, i): CreateFieldPayload => ({
            name: f.name,
            columnName: f.columnName || toSnakeCase(f.name),
            type: f.type,
            isNullable: f.isNullable,
            isUnique: f.isUnique,
            isIndexed: f.isIndexed,
            maxLength:  f.maxLength  ? parseInt(f.maxLength,  10) : undefined,
            precision:  f.precision  ? parseInt(f.precision,  10) : undefined,
            scale:      f.scale      ? parseInt(f.scale,      10) : undefined,
            defaultValue: f.defaultValue || undefined,
            allowedValues: NEEDS_ENUM.has(f.type) && f.allowedValues
              ? f.allowedValues.split(',').map(s => s.trim()).filter(Boolean)
              : undefined,
            displayOrder: i + 1,
          })),
      };

      const created = await metaApi.create(payload);
      setSubmitSuccess(true);
      setTimeout(() => navigate('/dev', { state: { newEntityId: created.id } }), 1500);
    } catch (err) {
      setSubmitError(err instanceof Error ? err.message : 'Failed to create entity');
    } finally {
      setSubmitting(false);
    }
  }

  const STEPS: { id: Step; label: string }[] = [
    { id: 'info',   label: '1. Entity info' },
    { id: 'fields', label: '2. Fields' },
    { id: 'review', label: '3. Review' },
  ];

  const canProceedFromInfo = name.trim().length > 0 && tableName.trim().length > 0;

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col">
      {/* Header */}
      <header className="bg-white border-b border-slate-200 px-6 py-4 flex items-center gap-4">
        <button onClick={() => navigate('/dev')} className="btn-ghost gap-1.5">
          <ArrowLeft className="w-4 h-4" />
          Developer Tool
        </button>
        <div className="flex items-center gap-2 pl-3 border-l border-slate-200">
          <Layers className="w-5 h-5 text-brand-600" />
          <h1 className="text-lg font-semibold text-slate-800">Create Business Object</h1>
        </div>

        {/* Stepper */}
        <div className="ml-auto flex items-center gap-1">
          {STEPS.map((s, i) => (
            <div key={s.id} className="flex items-center gap-1">
              <button
                onClick={() => setStep(s.id)}
                className={`text-xs px-3 py-1.5 rounded-full font-medium transition-colors ${
                  step === s.id
                    ? 'bg-brand-600 text-white'
                    : 'text-slate-400 hover:text-slate-700'
                }`}
              >
                {s.label}
              </button>
              {i < STEPS.length - 1 && <span className="text-slate-300 text-xs">›</span>}
            </div>
          ))}
        </div>
      </header>

      <div className="flex-1 max-w-4xl mx-auto w-full py-8 px-6">

        {/* ── Step 1: Info ──────────────────────────────────────────────── */}
        {step === 'info' && (
          <div className="space-y-6">
            <div>
              <h2 className="text-lg font-semibold text-slate-800 mb-1">Entity Information</h2>
              <p className="text-sm text-slate-500">Define the name and settings for the new business object.</p>
            </div>

            <div className="card p-6 space-y-5">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <label className="label">Entity Name <span className="text-red-500">*</span></label>
                  <input
                    value={name}
                    onChange={e => handleNameChange(e.target.value)}
                    placeholder="e.g. Customer, Invoice"
                    className="input-field"
                  />
                  <p className="mt-1 text-xs text-slate-400">PascalCase, letters/digits/underscore</p>
                </div>
                <div>
                  <label className="label">Display Name</label>
                  <input
                    value={displayName}
                    onChange={e => setDisplayName(e.target.value)}
                    placeholder="Human-readable label"
                    className="input-field"
                  />
                </div>
              </div>

              <div>
                <label className="label">Table Name <span className="text-red-500">*</span></label>
                <div className="flex gap-2 items-center">
                  <input
                    value={tableName}
                    onChange={e => setTableName(e.target.value)}
                    placeholder="snake_case_table"
                    className="input-field font-mono"
                  />
                  {name && tableName !== autoTable && (
                    <button
                      type="button"
                      onClick={() => setTableName(autoTable)}
                      className="btn-ghost text-xs whitespace-nowrap"
                    >
                      Use "{autoTable}"
                    </button>
                  )}
                </div>
              </div>

              <div>
                <label className="label">Description</label>
                <textarea
                  value={description}
                  onChange={e => setDescription(e.target.value)}
                  rows={2}
                  placeholder="Optional"
                  className="input-field resize-none"
                />
              </div>

              <div className="flex gap-6 pt-2">
                <label className="flex items-center gap-2.5 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={enableSoftDelete}
                    onChange={e => setEnableSoftDelete(e.target.checked)}
                    className="w-4 h-4 rounded border-slate-300 text-brand-600 focus:ring-brand-500"
                  />
                  <div>
                    <p className="text-sm font-medium text-slate-700">Soft Delete</p>
                    <p className="text-xs text-slate-400">Records flagged, not physically removed</p>
                  </div>
                </label>
                <label className="flex items-center gap-2.5 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={enableAudit}
                    onChange={e => setEnableAudit(e.target.checked)}
                    className="w-4 h-4 rounded border-slate-300 text-brand-600 focus:ring-brand-500"
                  />
                  <div>
                    <p className="text-sm font-medium text-slate-700">Audit Trail</p>
                    <p className="text-xs text-slate-400">CreatedAt / UpdatedAt auto-tracked</p>
                  </div>
                </label>
              </div>
            </div>

            <div className="flex items-start gap-2 text-xs text-slate-500 bg-blue-50 border border-blue-100 rounded-lg px-4 py-3">
              <Info className="w-4 h-4 text-blue-400 mt-0.5 shrink-0" />
              A <span className="font-mono mx-1">UNIQUEIDENTIFIER Id</span> primary key is added automatically.
            </div>

            <div className="flex justify-end">
              <button
                onClick={() => canProceedFromInfo && setStep('fields')}
                disabled={!canProceedFromInfo}
                className="btn-primary"
              >
                Next: Add Fields →
              </button>
            </div>
          </div>
        )}

        {/* ── Step 2: Fields ────────────────────────────────────────────── */}
        {step === 'fields' && (
          <div className="space-y-6">
            <div className="flex items-center justify-between">
              <div>
                <h2 className="text-lg font-semibold text-slate-800 mb-1">Define Fields</h2>
                <p className="text-sm text-slate-500">Add columns for <strong>{name}</strong>.</p>
              </div>
              <button onClick={() => setFields(f => [...f, newField()])} className="btn-secondary gap-1.5">
                <Plus className="w-4 h-4" /> Add Field
              </button>
            </div>

            {/* Auto PK — read-only preview */}
            <div className="card overflow-hidden opacity-70 pointer-events-none">
              <div className="flex items-center gap-3 px-4 py-3">
                <Key className="w-4 h-4 text-amber-500" />
                <span className="font-medium text-slate-700 text-sm w-36">Id</span>
                <span className="font-mono text-xs text-slate-500 w-36">id</span>
                <span className="text-xs bg-amber-100 text-amber-700 rounded-md px-2 py-0.5">Guid</span>
                <span className="ml-auto text-xs bg-amber-100 text-amber-600 rounded-full px-2 py-0.5 font-medium">Primary Key</span>
              </div>
            </div>

            {fields.map(field => (
              <div key={field.id} className="card overflow-hidden">
                <FieldRow
                  field={field}
                  onChange={patch => updateField(field.id, patch)}
                  onRemove={() => setFields(f => f.filter(x => x.id !== field.id))}
                />
              </div>
            ))}

            {fields.length === 0 && (
              <div className="text-center py-8 text-sm text-slate-400 border-2 border-dashed border-slate-200 rounded-xl">
                No fields yet.{' '}
                <button
                  onClick={() => setFields([newField()])}
                  className="text-brand-600 hover:underline"
                >
                  Add the first field
                </button>
              </div>
            )}

            <div className="flex justify-between">
              <button onClick={() => setStep('info')} className="btn-secondary">← Back</button>
              <button onClick={() => setStep('review')} className="btn-primary">Next: Review →</button>
            </div>
          </div>
        )}

        {/* ── Step 3: Review ────────────────────────────────────────────── */}
        {step === 'review' && (
          <form onSubmit={handleSubmit} className="space-y-6">
            <div>
              <h2 className="text-lg font-semibold text-slate-800 mb-1">Review & Create</h2>
              <p className="text-sm text-slate-500">Confirm before the entity and its DB table are created.</p>
            </div>

            <div className="card p-5 space-y-4">
              <div className="grid grid-cols-2 gap-4 text-sm">
                <div>
                  <p className="text-slate-400 text-xs mb-0.5">Entity name</p>
                  <p className="font-semibold text-slate-800">{name}</p>
                </div>
                <div>
                  <p className="text-slate-400 text-xs mb-0.5">Display name</p>
                  <p className="font-medium text-slate-700">{displayName || name}</p>
                </div>
                <div>
                  <p className="text-slate-400 text-xs mb-0.5">Table</p>
                  <p className="font-mono text-slate-700">{tableName}</p>
                </div>
                <div className="flex gap-3">
                  <span className={`text-xs rounded-full px-2 py-0.5 font-medium ${enableSoftDelete ? 'bg-teal-100 text-teal-700' : 'bg-slate-100 text-slate-400'}`}>
                    {enableSoftDelete ? '✓ Soft Delete' : '✗ Soft Delete'}
                  </span>
                  <span className={`text-xs rounded-full px-2 py-0.5 font-medium ${enableAudit ? 'bg-blue-100 text-blue-700' : 'bg-slate-100 text-slate-400'}`}>
                    {enableAudit ? '✓ Audit' : '✗ Audit'}
                  </span>
                </div>
              </div>
              {description && (
                <p className="text-sm text-slate-500 border-t border-slate-100 pt-3">{description}</p>
              )}
            </div>

            <div className="card overflow-hidden">
              <div className="px-4 py-3 bg-slate-50 border-b border-slate-100">
                <p className="text-sm font-semibold text-slate-700">
                  Fields ({fields.filter(f => f.name.trim()).length + 1} total incl. Id)
                </p>
              </div>
              <table className="w-full text-sm">
                <thead>
                  <tr className="text-left text-xs text-slate-400 border-b border-slate-100">
                    <th className="px-4 py-2">Name</th>
                    <th className="px-4 py-2">Column</th>
                    <th className="px-4 py-2">Type</th>
                    <th className="px-4 py-2">Nullable</th>
                  </tr>
                </thead>
                <tbody>
                  <tr className="border-b border-slate-100 bg-amber-50/50">
                    <td className="px-4 py-2 font-medium text-amber-700 flex items-center gap-1">
                      <Key className="w-3 h-3" /> Id
                    </td>
                    <td className="px-4 py-2 font-mono text-xs text-slate-500">id</td>
                    <td className="px-4 py-2 text-xs">Guid</td>
                    <td className="px-4 py-2 text-xs text-slate-400">not null</td>
                  </tr>
                  {fields.filter(f => f.name.trim()).map(f => (
                    <tr key={f.id} className="border-b border-slate-100 last:border-0">
                      <td className="px-4 py-2 font-medium text-slate-700">{f.name}</td>
                      <td className="px-4 py-2 font-mono text-xs text-slate-500">{f.columnName || toSnakeCase(f.name)}</td>
                      <td className="px-4 py-2 text-xs">{f.type}</td>
                      <td className="px-4 py-2 text-xs text-slate-400">{f.isNullable ? 'null' : 'not null'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            {submitSuccess && (
              <div className="flex items-center gap-2 rounded-lg bg-emerald-50 border border-emerald-200 px-4 py-3 text-sm text-emerald-700">
                <CheckCircle2 className="w-4 h-4 shrink-0" />
                Entity created successfully! Redirecting…
              </div>
            )}
            {submitError && (
              <div className="flex items-center gap-2 rounded-lg bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">
                <AlertCircle className="w-4 h-4 shrink-0" />
                {submitError}
              </div>
            )}

            <div className="flex justify-between">
              <button type="button" onClick={() => setStep('fields')} className="btn-secondary">← Back</button>
              <button type="submit" disabled={submitting} className="btn-primary px-6">
                {submitting ? (
                  <>
                    <span className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin" />
                    Creating…
                  </>
                ) : (
                  'Create Entity'
                )}
              </button>
            </div>
          </form>
        )}
      </div>
    </div>
  );
}

// ── Field row component ───────────────────────────────────────────────────────
interface FieldRowProps {
  field: FieldForm;
  onChange: (patch: Partial<FieldForm>) => void;
  onRemove: () => void;
}

function FieldRow({ field, onChange, onRemove }: FieldRowProps) {
  const [expanded, setExpanded] = useState(false);
  const showExtra = NEEDS_LENGTH.has(field.type) || NEEDS_DECIMAL.has(field.type) || NEEDS_ENUM.has(field.type);

  return (
    <div>
      <div className="flex items-center gap-3 px-4 py-3 flex-wrap">
        <input
          value={field.name}
          onChange={e => onChange({ name: e.target.value })}
          placeholder="FieldName"
          className="input-field w-36 font-medium text-sm"
        />
        <input
          value={field.columnName}
          onChange={e => onChange({ columnName: e.target.value })}
          placeholder="column_name"
          className="input-field w-36 font-mono text-xs"
        />
        <div className="relative">
          <select
            value={field.type}
            onChange={e => onChange({ type: e.target.value as ApiFieldType })}
            className="input-field w-28 pr-7 appearance-none cursor-pointer text-sm"
          >
            {FIELD_TYPES.map(t => <option key={t} value={t}>{t}</option>)}
          </select>
          <ChevronDown className="pointer-events-none absolute right-2 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" />
        </div>

        <label className="flex items-center gap-1.5 cursor-pointer">
          <input
            type="checkbox"
            checked={field.isNullable}
            onChange={e => onChange({ isNullable: e.target.checked })}
            className="w-3.5 h-3.5 rounded border-slate-300 text-brand-600"
          />
          <span className="text-xs text-slate-500">Nullable</span>
        </label>
        <label className="flex items-center gap-1.5 cursor-pointer">
          <input
            type="checkbox"
            checked={field.isUnique}
            onChange={e => onChange({ isUnique: e.target.checked })}
            className="w-3.5 h-3.5 rounded border-slate-300 text-brand-600"
          />
          <span className="text-xs text-slate-500">Unique</span>
        </label>
        <label className="flex items-center gap-1.5 cursor-pointer">
          <input
            type="checkbox"
            checked={field.isIndexed}
            onChange={e => onChange({ isIndexed: e.target.checked })}
            className="w-3.5 h-3.5 rounded border-slate-300 text-brand-600"
          />
          <span className="text-xs text-slate-500">Indexed</span>
        </label>

        <div className="flex-1" />

        {showExtra && (
          <button
            onClick={() => setExpanded(v => !v)}
            className="p-1 rounded hover:bg-slate-100 text-slate-400"
            title="More options"
          >
            <ChevronDown className={`w-4 h-4 transition-transform ${expanded ? 'rotate-180' : ''}`} />
          </button>
        )}
        <button
          onClick={onRemove}
          className="p-1 rounded hover:bg-red-100 text-slate-400 hover:text-red-600"
        >
          <Trash2 className="w-4 h-4" />
        </button>
      </div>

      {expanded && (
        <div className="px-4 pb-3 pt-0 grid grid-cols-3 gap-3 border-t border-slate-100 bg-slate-50">
          {NEEDS_LENGTH.has(field.type) && (
            <div>
              <label className="label text-xs">Max Length</label>
              <input
                type="number"
                value={field.maxLength}
                onChange={e => onChange({ maxLength: e.target.value })}
                placeholder="255"
                className="input-field text-xs"
              />
            </div>
          )}
          {NEEDS_DECIMAL.has(field.type) && (
            <>
              <div>
                <label className="label text-xs">Precision</label>
                <input type="number" value={field.precision} onChange={e => onChange({ precision: e.target.value })} placeholder="18" className="input-field text-xs" />
              </div>
              <div>
                <label className="label text-xs">Scale</label>
                <input type="number" value={field.scale} onChange={e => onChange({ scale: e.target.value })} placeholder="2" className="input-field text-xs" />
              </div>
            </>
          )}
          {NEEDS_ENUM.has(field.type) && (
            <div className="col-span-2">
              <label className="label text-xs">Allowed Values <span className="text-slate-400 font-normal">(comma-separated)</span></label>
              <input
                value={field.allowedValues}
                onChange={e => onChange({ allowedValues: e.target.value })}
                placeholder="Active, Inactive, Pending"
                className="input-field text-xs font-mono"
              />
            </div>
          )}
          <div>
            <label className="label text-xs">Default Value</label>
            <input
              value={field.defaultValue}
              onChange={e => onChange({ defaultValue: e.target.value })}
              placeholder="Optional"
              className="input-field text-xs"
            />
          </div>
        </div>
      )}
    </div>
  );
}
