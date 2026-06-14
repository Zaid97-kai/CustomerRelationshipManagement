import { useState, useEffect } from 'react';
import { X, Plus, Link2 } from 'lucide-react';
import { metaApi } from '../../api/meta';
import type { ApiEntity, ApiFieldType, CreateFieldPayload } from '../../types/api';

const PRIMITIVE_TYPES: ApiFieldType[] = [
  'String', 'Int', 'Long', 'Decimal', 'Bool',
  'DateTime', 'Date', 'Time', 'Guid', 'Json',
  'Money', 'Email', 'Url', 'Phone', 'Color', 'Enum', 'Binary',
];

type ElementType = 'field' | 'index';

interface Props {
  entity: ApiEntity;
  onClose: () => void;
  onSaved: () => void;
}

function toSnakeCase(s: string) {
  return s
    .replace(/([A-Z])/g, '_$1')
    .replace(/\s+/g, '_')
    .replace(/[^a-zA-Z0-9_]/g, '')
    .replace(/^_/, '')
    .toLowerCase();
}

export default function AddElementModal({ entity, onClose, onSaved }: Props) {
  const [elementType, setElementType] = useState<ElementType>('field');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Field form state
  const [name, setName] = useState('');
  const [columnName, setColumnName] = useState('');
  const [type, setType] = useState<ApiFieldType>('String');
  const [nullable, setNullable] = useState(true);
  const [unique, setUnique] = useState(false);
  const [indexed, setIndexed] = useState(false);
  const [maxLength, setMaxLength] = useState('');
  const [defaultValue, setDefaultValue] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [allowedValues, setAllowedValues] = useState('');

  // Reference field state
  const [allEntities, setAllEntities] = useState<ApiEntity[]>([]);
  const [refEntity, setRefEntity] = useState('');
  const [loadingEntities, setLoadingEntities] = useState(false);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  // Load sibling entities when Reference type is selected
  useEffect(() => {
    if (type !== 'Reference') return;
    if (allEntities.length > 0) return;
    setLoadingEntities(true);
    metaApi.getAll(false)
      .then(ents => {
        setAllEntities(ents.filter(e => e.name !== entity.name));
        if (ents.length > 0 && !refEntity) setRefEntity(ents[0].name);
      })
      .catch(() => setError('Failed to load entities'))
      .finally(() => setLoadingEntities(false));
  }, [type]); // eslint-disable-line react-hooks/exhaustive-deps

  // Auto-derive column name from field name
  useEffect(() => {
    if (type === 'Reference' && refEntity) {
      setColumnName(toSnakeCase(name || refEntity) + '_id');
    } else {
      setColumnName(toSnakeCase(name));
    }
  }, [name, type, refEntity]);

  // When type switches to Reference, default the field name to the target entity name
  useEffect(() => {
    if (type === 'Reference' && refEntity && !name) {
      setName(refEntity);
    }
  }, [refEntity]); // eslint-disable-line react-hooks/exhaustive-deps

  async function handleSaveField() {
    if (!name.trim()) { setError('Field name is required'); return; }
    if (type === 'Reference' && !refEntity) { setError('Please select a target entity'); return; }

    setSaving(true);
    setError(null);
    try {
      const payload: CreateFieldPayload = {
        name: name.trim(),
        columnName: columnName.trim() || toSnakeCase(name),
        type,
        isNullable: nullable,
        isUnique: unique,
        isIndexed: indexed,
        displayName: displayName.trim() || name.trim(),
        maxLength: type === 'String' && maxLength ? parseInt(maxLength) : undefined,
        defaultValue: defaultValue.trim() || undefined,
        allowedValues: type === 'Enum' && allowedValues
          ? allowedValues.split(',').map(s => s.trim()).filter(Boolean)
          : undefined,
        ...(type === 'Reference' ? { isForeignKey: true, referenceEntityName: refEntity } : {}),
        displayOrder: entity.fields.length,
      };
      await metaApi.addField(entity.name, payload);
      onSaved();
    } catch (err: unknown) {
      const msg =
        (err as { response?: { data?: { message?: string } } })?.response?.data?.message
        ?? (err instanceof Error ? err.message : 'Failed to add field');
      setError(msg);
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center">
      <div className="absolute inset-0 bg-black/40" onClick={onClose} />
      <div className="relative bg-white rounded-2xl shadow-xl w-full max-w-lg mx-4 overflow-hidden flex flex-col max-h-[90vh]">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-slate-100 shrink-0">
          <h2 className="text-base font-semibold text-slate-800">Add Element</h2>
          <button onClick={onClose} className="p-1 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
            <X className="w-4 h-4" />
          </button>
        </div>

        {/* Type selector */}
        <div className="px-6 pt-4 shrink-0">
          <div className="flex gap-2 bg-slate-100 p-1 rounded-xl">
            {(['field', 'index'] as ElementType[]).map(t => (
              <button
                key={t}
                onClick={() => setElementType(t)}
                className={`flex-1 py-1.5 text-sm font-medium rounded-lg capitalize transition-colors ${
                  elementType === t
                    ? 'bg-white text-slate-800 shadow-sm'
                    : 'text-slate-500 hover:text-slate-700'
                }`}
              >
                {t === 'field' ? 'Field' : 'Index'}
              </button>
            ))}
          </div>
        </div>

        {/* Body */}
        <div className="px-6 py-4 overflow-y-auto flex-1">
          {elementType === 'field' ? (
            <div className="space-y-4">
              {/* Type selector first so layout adapts */}
              <div>
                <label className="label">Field Type</label>
                <div className="grid grid-cols-2 gap-2">
                  <button
                    onClick={() => setType('Reference')}
                    className={`flex items-center gap-2 px-3 py-2 rounded-lg border text-sm font-medium transition-colors ${
                      type === 'Reference'
                        ? 'border-brand-500 bg-brand-50 text-brand-700'
                        : 'border-slate-200 text-slate-600 hover:border-slate-300'
                    }`}
                  >
                    <Link2 className="w-4 h-4" />
                    Reference (FK)
                  </button>
                  <div>
                    <select
                      className="input-field"
                      value={type === 'Reference' ? '' : type}
                      onChange={e => { if (e.target.value) setType(e.target.value as ApiFieldType); }}
                      onClick={() => { if (type === 'Reference') setType('String'); }}
                    >
                      {type === 'Reference' && <option value="">— Primitive type —</option>}
                      {PRIMITIVE_TYPES.map(t => (
                        <option key={t} value={t}>{t}</option>
                      ))}
                    </select>
                  </div>
                </div>
              </div>

              {/* Reference target entity picker */}
              {type === 'Reference' && (
                <div className="rounded-xl border border-brand-200 bg-brand-50 p-4 space-y-3">
                  <p className="text-xs font-medium text-brand-700 flex items-center gap-1.5">
                    <Link2 className="w-3.5 h-3.5" />
                    Foreign key to another object
                  </p>
                  <div>
                    <label className="label">Target Object *</label>
                    {loadingEntities ? (
                      <p className="text-sm text-slate-400">Loading objects…</p>
                    ) : allEntities.length === 0 ? (
                      <p className="text-sm text-slate-400">No other objects exist yet</p>
                    ) : (
                      <select
                        className="input-field"
                        value={refEntity}
                        onChange={e => {
                          setRefEntity(e.target.value);
                          if (!name) setName(e.target.value);
                        }}
                      >
                        {allEntities.map(e => (
                          <option key={e.name} value={e.name}>
                            {e.displayName || e.name} ({e.tableName})
                          </option>
                        ))}
                      </select>
                    )}
                  </div>
                </div>
              )}

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="label">Field Name *</label>
                  <input
                    className="input-field"
                    placeholder={type === 'Reference' ? (refEntity || 'e.g. Customer') : 'e.g. FirstName'}
                    value={name}
                    onChange={e => setName(e.target.value)}
                    autoFocus={type !== 'Reference'}
                  />
                </div>
                <div>
                  <label className="label">Display Name</label>
                  <input
                    className="input-field"
                    placeholder={name || 'Label'}
                    value={displayName}
                    onChange={e => setDisplayName(e.target.value)}
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="label">Column Name</label>
                  <input
                    className="input-field font-mono text-sm"
                    value={columnName}
                    onChange={e => setColumnName(e.target.value)}
                    placeholder="auto"
                  />
                </div>
                {type !== 'Reference' && (
                  <div>
                    <label className="label">Type</label>
                    <select
                      className="input-field"
                      value={type}
                      onChange={e => setType(e.target.value as ApiFieldType)}
                    >
                      {PRIMITIVE_TYPES.map(t => (
                        <option key={t} value={t}>{t}</option>
                      ))}
                    </select>
                  </div>
                )}
              </div>

              {type === 'String' && (
                <div>
                  <label className="label">Max Length</label>
                  <input
                    className="input-field"
                    type="number"
                    placeholder="Leave blank for unlimited"
                    value={maxLength}
                    onChange={e => setMaxLength(e.target.value)}
                  />
                </div>
              )}

              {type === 'Enum' && (
                <div>
                  <label className="label">Allowed Values (comma-separated)</label>
                  <input
                    className="input-field"
                    placeholder="Active, Inactive, Pending"
                    value={allowedValues}
                    onChange={e => setAllowedValues(e.target.value)}
                  />
                </div>
              )}

              {type !== 'Reference' && (
                <div>
                  <label className="label">Default Value</label>
                  <input
                    className="input-field"
                    value={defaultValue}
                    onChange={e => setDefaultValue(e.target.value)}
                    placeholder="Optional"
                  />
                </div>
              )}

              <div className="grid grid-cols-3 gap-3 pt-1">
                {([
                  ['Nullable', nullable, setNullable],
                  ['Unique', unique, setUnique],
                  ['Indexed', indexed, setIndexed],
                ] as [string, boolean, (v: boolean) => void][]).map(([label, val, set]) => (
                  <label key={label} className="flex items-center gap-2 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={val}
                      onChange={e => set(e.target.checked)}
                      className="w-4 h-4 accent-brand-600 rounded"
                    />
                    <span className="text-sm text-slate-700">{label}</span>
                  </label>
                ))}
              </div>
            </div>
          ) : (
            <div className="py-8 text-center text-slate-400">
              <div className="w-12 h-12 rounded-xl bg-slate-100 flex items-center justify-center mx-auto mb-3">
                <span className="text-2xl">🗂️</span>
              </div>
              <p className="text-sm font-medium text-slate-600 mb-1">Index management</p>
              <p className="text-xs">
                Create indexes by toggling <strong>Indexed</strong> or <strong>Unique</strong> on a field,
                or define composite indexes via the schema migration tool.
              </p>
            </div>
          )}

          {error && (
            <p className="mt-3 text-sm text-red-600 bg-red-50 border border-red-200 rounded-lg px-3 py-2">{error}</p>
          )}
        </div>

        {/* Footer */}
        <div className="flex items-center justify-end gap-2 px-6 py-4 border-t border-slate-100 bg-slate-50 shrink-0">
          <button onClick={onClose} className="btn-secondary text-sm">Cancel</button>
          {elementType === 'field' && (
            <button onClick={handleSaveField} disabled={saving} className="btn-primary text-sm">
              {saving ? (
                <span className="w-4 h-4 border-2 border-white/40 border-t-white rounded-full animate-spin" />
              ) : (
                <Plus className="w-4 h-4" />
              )}
              Add Field
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
