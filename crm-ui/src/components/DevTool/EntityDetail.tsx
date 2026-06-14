import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Database, Key, Hash, Calendar, Trash2, Edit3,
  Plus, RefreshCw, CheckCircle2, AlertCircle, Table2, Link2,
} from 'lucide-react';
import type { ApiEntity, ApiField } from '../../types/api';
import { metaApi } from '../../api/meta';
import EditEntityModal from './EditEntityModal';
import AddElementModal from './AddElementModal';

const TYPE_BADGE: Record<string, string> = {
  String:   'bg-blue-100 text-blue-700',
  Int:      'bg-purple-100 text-purple-700',
  Long:     'bg-violet-100 text-violet-700',
  Decimal:  'bg-orange-100 text-orange-700',
  Bool:     'bg-teal-100 text-teal-700',
  DateTime: 'bg-pink-100 text-pink-700',
  Date:     'bg-rose-100 text-rose-700',
  Time:     'bg-red-100 text-red-700',
  Guid:     'bg-slate-100 text-slate-600',
  Json:     'bg-lime-100 text-lime-700',
  Money:    'bg-emerald-100 text-emerald-700',
  Email:    'bg-cyan-100 text-cyan-700',
  Url:      'bg-sky-100 text-sky-700',
  Phone:    'bg-indigo-100 text-indigo-700',
  Color:    'bg-fuchsia-100 text-fuchsia-700',
  Enum:      'bg-amber-100 text-amber-700',
  Binary:    'bg-stone-100 text-stone-600',
  Reference: 'bg-green-100 text-green-700',
};

function FieldRow({
  field,
  onRemove,
  removing,
}: {
  field: ApiField;
  onRemove: () => void;
  removing: boolean;
}) {
  return (
    <tr className="border-b border-slate-100 hover:bg-slate-50 transition-colors group">
      <td className="px-4 py-2.5 text-sm">
        <div className="flex items-center gap-2">
          {field.isPrimaryKey && (
            <Key className="w-3 h-3 text-amber-500 shrink-0" />
          )}
          <span className="font-medium text-slate-800">{field.name}</span>
          {field.isUnique && (
            <span className="text-xs bg-violet-100 text-violet-600 rounded px-1">unique</span>
          )}
          {field.isIndexed && !field.isPrimaryKey && (
            <span className="text-xs bg-slate-100 text-slate-500 rounded px-1">idx</span>
          )}
        </div>
        <p className="text-xs text-slate-400 font-mono">{field.columnName}</p>
      </td>
      <td className="px-4 py-2.5">
        <span className={`text-xs font-medium rounded-md px-2 py-0.5 ${TYPE_BADGE[field.typeName] ?? 'bg-slate-100 text-slate-600'}`}>
          {field.typeName}
        </span>
        {field.isForeignKey && field.referenceEntityName && (
          <span className="ml-1.5 inline-flex items-center gap-0.5 text-xs text-green-700 font-medium">
            <Link2 className="w-3 h-3" />
            {field.referenceEntityName}
          </span>
        )}
      </td>
      <td className="px-4 py-2.5 text-xs text-center">
        {field.isNullable ? (
          <span className="text-slate-400">null</span>
        ) : (
          <span className="font-medium text-slate-700">not null</span>
        )}
      </td>
      <td className="px-4 py-2.5 text-xs text-slate-500 font-mono">
        {field.maxLength ? `max ${field.maxLength}` : ''}
        {field.defaultValue ? (
          <span className="bg-slate-100 rounded px-1 ml-1">{field.defaultValue}</span>
        ) : null}
      </td>
      <td className="px-4 py-2.5 text-right opacity-0 group-hover:opacity-100 transition-opacity">
        <button className="p-1 rounded hover:bg-slate-200 text-slate-400 hover:text-slate-700 mr-1">
          <Edit3 className="w-3.5 h-3.5" />
        </button>
        {!field.isPrimaryKey && (
          <button
            onClick={onRemove}
            disabled={removing}
            className="p-1 rounded hover:bg-red-100 text-slate-400 hover:text-red-600 disabled:opacity-40"
            title="Remove field"
          >
            {removing ? (
              <RefreshCw className="w-3.5 h-3.5 animate-spin" />
            ) : (
              <Trash2 className="w-3.5 h-3.5" />
            )}
          </button>
        )}
      </td>
    </tr>
  );
}

interface Props {
  entity: ApiEntity;
  onDelete: () => void;
  onRefresh: () => void;
}

export default function EntityDetail({ entity, onDelete, onRefresh }: Props) {
  const navigate = useNavigate();
  const [removingFieldId, setRemovingFieldId] = useState<string | null>(null);
  const [notice, setNotice] = useState<{ ok: boolean; msg: string } | null>(null);
  const [showEditModal, setShowEditModal] = useState(false);
  const [showAddModal, setShowAddModal] = useState(false);

  async function handleRemoveField(field: ApiField) {
    if (!confirm(`Remove field "${field.name}" from "${entity.name}"? The column will be dropped from the database.`)) return;
    setRemovingFieldId(field.id);
    try {
      await metaApi.removeField(entity.name, field.id);
      setNotice({ ok: true, msg: `Field "${field.name}" removed.` });
      onRefresh();
    } catch (err) {
      setNotice({ ok: false, msg: err instanceof Error ? err.message : 'Failed to remove field' });
    } finally {
      setRemovingFieldId(null);
      setTimeout(() => setNotice(null), 4000);
    }
  }

  function handleEntitySaved() {
    setShowEditModal(false);
    onRefresh();
  }

  function handleElementSaved() {
    setShowAddModal(false);
    onRefresh();
  }

  const sorted = [...entity.fields].sort((a, b) => a.displayOrder - b.displayOrder);

  return (
    <>
      <div className="p-6 space-y-6">
        {/* Entity header */}
        <div className="flex items-start justify-between gap-4">
          <div className="flex items-center gap-3 min-w-0">
            <div className="w-10 h-10 rounded-xl bg-brand-600 flex items-center justify-center text-white font-bold text-lg shrink-0">
              {entity.name[0]}
            </div>
            <div className="min-w-0">
              <h2 className="text-xl font-bold text-slate-800 truncate">{entity.displayName || entity.name}</h2>
              <p className="text-sm text-slate-500 font-mono truncate">{entity.tableName}</p>
            </div>
          </div>
          <div className="flex items-center gap-2 shrink-0">
            <button
              onClick={() => navigate(`/entities/${entity.name}/records`)}
              className="btn-secondary text-xs gap-1.5"
            >
              <Table2 className="w-3.5 h-3.5" />
              Records
            </button>
            <button onClick={() => setShowEditModal(true)} className="btn-secondary text-xs">
              Edit
            </button>
            <button onClick={onDelete} className="btn-danger text-xs">Delete</button>
          </div>
        </div>

        {entity.description && (
          <p className="text-sm text-slate-500 -mt-2">{entity.description}</p>
        )}

        {/* Meta badges */}
        <div className="flex flex-wrap gap-2">
          <span className="inline-flex items-center gap-1.5 text-xs bg-slate-100 text-slate-600 rounded-full px-3 py-1">
            <Hash className="w-3 h-3" /> v{entity.schemaVersion}
          </span>
          {entity.enableSoftDelete && (
            <span className="inline-flex items-center gap-1.5 text-xs bg-teal-50 text-teal-700 rounded-full px-3 py-1">
              <Trash2 className="w-3 h-3" /> Soft Delete
            </span>
          )}
          {entity.enableAudit && (
            <span className="inline-flex items-center gap-1.5 text-xs bg-blue-50 text-blue-700 rounded-full px-3 py-1">
              <Calendar className="w-3 h-3" /> Audit Trail
            </span>
          )}
        </div>

        {/* Notice banner */}
        {notice && (
          <div className={`flex items-center gap-2 rounded-lg px-4 py-2.5 text-sm ${
            notice.ok
              ? 'bg-emerald-50 border border-emerald-200 text-emerald-700'
              : 'bg-red-50 border border-red-200 text-red-700'
          }`}>
            {notice.ok ? <CheckCircle2 className="w-4 h-4 shrink-0" /> : <AlertCircle className="w-4 h-4 shrink-0" />}
            {notice.msg}
          </div>
        )}

        {/* Fields table */}
        <div className="card overflow-hidden">
          <div className="flex items-center justify-between px-4 py-3 border-b border-slate-100">
            <h3 className="text-sm font-semibold text-slate-700 flex items-center gap-2">
              <Database className="w-4 h-4 text-slate-400" />
              Fields
              <span className="text-xs bg-slate-100 text-slate-500 rounded-full px-1.5">{entity.fields.length}</span>
            </h3>
            <button
              onClick={() => setShowAddModal(true)}
              className="btn-secondary text-xs gap-1"
            >
              <Plus className="w-3.5 h-3.5" /> Add Element
            </button>
          </div>
          <div className="overflow-x-auto">
            <table className="w-full">
              <thead>
                <tr className="text-left text-xs font-medium text-slate-400 uppercase tracking-wide bg-slate-50">
                  <th className="px-4 py-2.5">Name / Column</th>
                  <th className="px-4 py-2.5">Type</th>
                  <th className="px-4 py-2.5 text-center">Nullable</th>
                  <th className="px-4 py-2.5">Constraints</th>
                  <th className="px-4 py-2.5" />
                </tr>
              </thead>
              <tbody>
                {sorted.map(field => (
                  <FieldRow
                    key={field.id}
                    field={field}
                    onRemove={() => handleRemoveField(field)}
                    removing={removingFieldId === field.id}
                  />
                ))}
              </tbody>
            </table>
          </div>
        </div>

        {/* Indexes */}
        {entity.indexes.length > 0 && (
          <div className="card overflow-hidden">
            <div className="px-4 py-3 border-b border-slate-100">
              <h3 className="text-sm font-semibold text-slate-700">Indexes ({entity.indexes.length})</h3>
            </div>
            <div className="divide-y divide-slate-100">
              {entity.indexes.map(idx => (
                <div key={idx.id} className="px-4 py-2.5 flex items-center gap-3 text-sm">
                  <span className="font-mono text-slate-700">{idx.name}</span>
                  <span className="text-xs bg-slate-100 text-slate-500 rounded px-1.5">{idx.type}</span>
                  <span className="text-xs text-slate-400">{idx.fields.join(', ')}</span>
                </div>
              ))}
            </div>
          </div>
        )}

        {/* Footer */}
        <div className="flex items-center gap-4 text-xs text-slate-400">
          <span>Created {new Date(entity.createdAt).toLocaleDateString()}</span>
          {entity.updatedAt && (
            <span>Updated {new Date(entity.updatedAt).toLocaleDateString()}</span>
          )}
        </div>
      </div>

      {showEditModal && (
        <EditEntityModal
          entity={entity}
          onClose={() => setShowEditModal(false)}
          onSaved={handleEntitySaved}
        />
      )}

      {showAddModal && (
        <AddElementModal
          entity={entity}
          onClose={() => setShowAddModal(false)}
          onSaved={handleElementSaved}
        />
      )}
    </>
  );
}
