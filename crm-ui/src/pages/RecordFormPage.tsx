import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Save, RefreshCw, AlertCircle, CheckCircle2,
} from 'lucide-react';
import { metaApi } from '../api/meta';
import { dataApi } from '../api/data';
import type { ApiEntity, ApiField } from '../types/api';
import FieldInput from '../components/Records/FieldInput';
import { loadLayout } from './FormDesignerPage';

export default function RecordFormPage() {
  const { name, id } = useParams<{ name: string; id?: string }>();
  const navigate = useNavigate();
  const isEdit = Boolean(id);

  const [entity, setEntity] = useState<ApiEntity | null>(null);
  const [values, setValues] = useState<Record<string, unknown>>({});
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState(false);

  // Load entity schema (and existing record if editing)
  useEffect(() => {
    if (!name) return;
    let cancelled = false;

    async function load() {
      setLoading(true);
      setError(null);
      try {
        const ent = await metaApi.get(name!);
        if (cancelled) return;
        setEntity(ent);

        if (isEdit && id) {
          const existing = await dataApi.getById(name!, id);
          if (cancelled) return;
          // Map by field name (API may return camelCase column names)
          const initial: Record<string, unknown> = {};
          ent.fields.filter(f => !f.isPrimaryKey).forEach(f => {
            initial[f.name] = existing[f.name] ?? existing[f.columnName] ?? '';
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
  }, [name, id, isEdit]);

  function handleChange(fieldName: string, value: unknown) {
    setValues(prev => ({ ...prev, [fieldName]: value }));
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    if (!name || !entity) return;
    setSaving(true);
    setError(null);
    try {
      // Convert empty strings to null for nullable fields
      const payload: Record<string, unknown> = {};
      entity.fields.filter(f => !f.isPrimaryKey).forEach(f => {
        const raw = values[f.name];
        payload[f.name] = raw === '' ? null : raw;
      });

      if (isEdit && id) {
        await dataApi.update(name, id, payload);
      } else {
        await dataApi.create(name, payload);
      }
      setSuccess(true);
      setTimeout(() => navigate(`/entities/${name}/records`), 1200);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Save failed');
    } finally {
      setSaving(false);
    }
  }

  // Use designer layout if available; fall back to default field order
  const editableFields = entity
    ? (() => {
        const layout = loadLayout(entity);
        return layout
          .filter(l => l.visible)
          .map(l => {
            const f = entity.fields.find(f => f.id === l.fieldId);
            return f ? { ...f, displayName: l.label || f.displayName } : null;
          })
          .filter((f): f is ApiField => f !== null);
      })()
    : [];

  if (loading) {
    return (
      <div className="flex items-center justify-center h-screen bg-slate-50">
        <RefreshCw className="w-6 h-6 text-brand-500 animate-spin" />
      </div>
    );
  }

  if (error && !entity) {
    return (
      <div className="flex flex-col items-center justify-center h-screen bg-slate-50 p-8 text-center">
        <AlertCircle className="w-8 h-8 text-red-400 mb-3" />
        <p className="text-sm text-slate-600">{error}</p>
        <button className="btn-secondary mt-4 text-sm" onClick={() => navigate(-1)}>Go Back</button>
      </div>
    );
  }

  return (
    <div className="min-h-screen bg-slate-50">
      {/* Header */}
      <header className="bg-white border-b border-slate-200 px-6 py-3 flex items-center gap-4 sticky top-0 z-10">
        <button
          onClick={() => navigate(`/entities/${name}/records`)}
          className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100"
        >
          <ArrowLeft className="w-4 h-4" />
        </button>
        <div>
          <h1 className="font-semibold text-slate-800 text-sm">
            {isEdit ? 'Edit Record' : 'New Record'}
          </h1>
          <p className="text-xs text-slate-400">{entity?.displayName || name}</p>
        </div>
        <div className="flex-1" />
        <button
          onClick={() => navigate(`/entities/${name}/designer`)}
          className="btn-ghost text-xs"
        >
          Form Designer
        </button>
        <button
          type="submit"
          form="record-form"
          disabled={saving || success}
          className="btn-primary text-sm gap-2"
        >
          {saving ? (
            <RefreshCw className="w-4 h-4 animate-spin" />
          ) : success ? (
            <CheckCircle2 className="w-4 h-4" />
          ) : (
            <Save className="w-4 h-4" />
          )}
          {saving ? 'Saving…' : success ? 'Saved!' : isEdit ? 'Save Changes' : 'Create Record'}
        </button>
      </header>

      {/* Form */}
      <div className="max-w-2xl mx-auto py-8 px-4">
        {error && (
          <div className="mb-6 flex items-center gap-2 bg-red-50 border border-red-200 text-red-700 rounded-xl px-4 py-3 text-sm">
            <AlertCircle className="w-4 h-4 shrink-0" />
            {error}
          </div>
        )}

        {success && (
          <div className="mb-6 flex items-center gap-2 bg-emerald-50 border border-emerald-200 text-emerald-700 rounded-xl px-4 py-3 text-sm">
            <CheckCircle2 className="w-4 h-4 shrink-0" />
            Record {isEdit ? 'updated' : 'created'} successfully. Redirecting…
          </div>
        )}

        <form id="record-form" onSubmit={handleSubmit} className="space-y-5">
          {editableFields.map(field => (
            <FieldInput
              key={field.id}
              field={field}
              value={values[field.name] ?? ''}
              onChange={val => handleChange(field.name, val)}
            />
          ))}

          {editableFields.length === 0 && (
            <div className="text-center py-12 text-slate-400 text-sm">
              This entity has no editable fields.
            </div>
          )}
        </form>
      </div>
    </div>
  );
}
