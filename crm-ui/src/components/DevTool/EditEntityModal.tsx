import { useState, useEffect } from 'react';
import { X, Save, Tag } from 'lucide-react';
import { metaApi } from '../../api/meta';
import type { ApiEntity } from '../../types/api';

interface Props {
  entity: ApiEntity;
  onClose: () => void;
  onSaved: () => void;
}

export default function EditEntityModal({ entity, onClose, onSaved }: Props) {
  const [displayName, setDisplayName] = useState(entity.displayName || '');
  const [description, setDescription] = useState(entity.description || '');
  const [softDelete, setSoftDelete] = useState(entity.enableSoftDelete);
  const [audit, setAudit] = useState(entity.enableAudit);
  const [displayValueFieldName, setDisplayValueFieldName] = useState(entity.displayValueFieldName || '');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Only String fields (non-PK) are valid display values
  const stringFields = entity.fields.filter(
    f => !f.isPrimaryKey && f.typeName === 'String',
  ).sort((a, b) => a.displayOrder - b.displayOrder);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose(); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [onClose]);

  async function handleSave() {
    setSaving(true);
    setError(null);
    try {
      await metaApi.update(entity.name, {
        displayName,
        description,
        enableSoftDelete: softDelete,
        enableAudit: audit,
        displayValueFieldName: displayValueFieldName || null,
      });
      onSaved();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center">
      <div className="absolute inset-0 bg-black/40" onClick={onClose} />
      <div className="relative bg-white rounded-2xl shadow-xl w-full max-w-md mx-4 overflow-hidden">
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-slate-100">
          <h2 className="text-base font-semibold text-slate-800">Edit Entity</h2>
          <button onClick={onClose} className="p-1 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100">
            <X className="w-4 h-4" />
          </button>
        </div>

        {/* Body */}
        <div className="px-6 py-5 space-y-4">
          <div>
            <p className="text-xs text-slate-400 mb-1 font-mono">{entity.name} · {entity.tableName}</p>
          </div>

          <div>
            <label className="label">Display Name</label>
            <input
              className="input-field"
              value={displayName}
              onChange={e => setDisplayName(e.target.value)}
              placeholder={entity.name}
            />
          </div>

          <div>
            <label className="label">Description</label>
            <textarea
              className="input-field resize-none"
              rows={3}
              value={description}
              onChange={e => setDescription(e.target.value)}
              placeholder="Describe this entity…"
            />
          </div>

          {/* Display Value Field */}
          <div>
            <label className="label flex items-center gap-1.5">
              <Tag className="w-3.5 h-3.5 text-slate-400" />
              Display Value Field
            </label>
            <p className="text-xs text-slate-400 mb-1.5">
              The field shown as the label when this object appears in reference dropdowns.
              Only String fields are allowed.
            </p>
            {stringFields.length === 0 ? (
              <p className="text-xs text-slate-400 italic">
                No String fields available. Add a String field first.
              </p>
            ) : (
              <select
                className="input-field"
                value={displayValueFieldName}
                onChange={e => setDisplayValueFieldName(e.target.value)}
              >
                <option value="">— auto (first string field) —</option>
                {stringFields.map(f => (
                  <option key={f.id} value={f.name}>
                    {f.displayName || f.name}
                  </option>
                ))}
              </select>
            )}
          </div>

          <div className="space-y-3 pt-1 border-t border-slate-100">
            <label className="flex items-center justify-between gap-3 cursor-pointer">
              <div>
                <p className="text-sm font-medium text-slate-700">Soft Delete</p>
                <p className="text-xs text-slate-400">Records are flagged as deleted, not removed</p>
              </div>
              <button
                type="button"
                onClick={() => setSoftDelete(v => !v)}
                className={`relative w-10 h-5 rounded-full transition-colors ${softDelete ? 'bg-brand-600' : 'bg-slate-200'}`}
              >
                <span className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full shadow transition-transform ${softDelete ? 'translate-x-5' : ''}`} />
              </button>
            </label>

            <label className="flex items-center justify-between gap-3 cursor-pointer">
              <div>
                <p className="text-sm font-medium text-slate-700">Audit Trail</p>
                <p className="text-xs text-slate-400">Track who created / modified records</p>
              </div>
              <button
                type="button"
                onClick={() => setAudit(v => !v)}
                className={`relative w-10 h-5 rounded-full transition-colors ${audit ? 'bg-brand-600' : 'bg-slate-200'}`}
              >
                <span className={`absolute top-0.5 left-0.5 w-4 h-4 bg-white rounded-full shadow transition-transform ${audit ? 'translate-x-5' : ''}`} />
              </button>
            </label>
          </div>

          {error && (
            <p className="text-sm text-red-600 bg-red-50 border border-red-200 rounded-lg px-3 py-2">{error}</p>
          )}
        </div>

        {/* Footer */}
        <div className="flex items-center justify-end gap-2 px-6 py-4 border-t border-slate-100 bg-slate-50">
          <button onClick={onClose} className="btn-secondary text-sm">Cancel</button>
          <button onClick={handleSave} disabled={saving} className="btn-primary text-sm">
            {saving ? (
              <span className="w-4 h-4 border-2 border-white/40 border-t-white rounded-full animate-spin" />
            ) : (
              <Save className="w-4 h-4" />
            )}
            Save Changes
          </button>
        </div>
      </div>
    </div>
  );
}
