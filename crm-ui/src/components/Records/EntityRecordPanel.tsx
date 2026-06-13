import { useState, useEffect, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Plus, Search, Trash2, Edit3, RefreshCw, AlertCircle,
  ChevronLeft, ChevronRight, Table2, Settings, ExternalLink,
} from 'lucide-react';
import { metaApi } from '../../api/meta';
import { dataApi } from '../../api/data';
import type { ApiEntity, ApiField } from '../../types/api';

const PAGE_SIZE = 20;

function cellValue(value: unknown): string {
  if (value === null || value === undefined) return '—';
  if (typeof value === 'boolean') return value ? 'Yes' : 'No';
  if (typeof value === 'string' && value.length > 60) return value.slice(0, 60) + '…';
  return String(value);
}

interface Props {
  entityName: string;
}

export default function EntityRecordPanel({ entityName }: Props) {
  const navigate = useNavigate();

  const [entity, setEntity] = useState<ApiEntity | null>(null);
  const [records, setRecords] = useState<Record<string, unknown>[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [deletingId, setDeletingId] = useState<string | null>(null);

  const loadData = useCallback(async (currentPage = 1, searchTerm = '') => {
    setLoading(true);
    setError(null);
    try {
      const [ent, paged] = await Promise.all([
        metaApi.get(entityName),
        dataApi.getAll(entityName, { page: currentPage, pageSize: PAGE_SIZE, search: searchTerm || undefined }),
      ]);
      setEntity(ent);
      setRecords(paged.items);
      setTotalPages(paged.totalPages || 1);
      setTotalCount(paged.totalCount);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load records');
    } finally {
      setLoading(false);
    }
  }, [entityName]);

  // Reset and reload whenever the entity changes
  useEffect(() => {
    setSearch('');
    setPage(1);
    setRecords([]);
    setEntity(null);
    loadData(1, '');
  }, [loadData]);

  function handleSearch(e: React.FormEvent) {
    e.preventDefault();
    setPage(1);
    loadData(1, search);
  }

  function changePage(p: number) {
    setPage(p);
    loadData(p, search);
  }

  async function handleDelete(id: string) {
    if (!confirm('Delete this record? This cannot be undone.')) return;
    setDeletingId(id);
    try {
      await dataApi.delete(entityName, id);
      loadData(page, search);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Delete failed');
    } finally {
      setDeletingId(null);
    }
  }

  const visibleFields: ApiField[] = entity
    ? entity.fields.filter(f => !f.isPrimaryKey).slice(0, 7)
    : [];
  const pkField = entity?.fields.find(f => f.isPrimaryKey);

  return (
    <div className="flex flex-col h-full">
      {/* Panel header */}
      <div className="flex items-center gap-3 mb-4">
        <div className="flex items-center gap-2 min-w-0">
          <Table2 className="w-5 h-5 text-slate-400 shrink-0" />
          <h1 className="text-xl font-bold text-slate-800 truncate">
            {entity?.displayName || entityName}
          </h1>
          <span className="text-xs bg-slate-100 text-slate-500 rounded-full px-2 py-0.5 shrink-0 font-medium">
            {totalCount} records
          </span>
        </div>
        <div className="flex-1" />
        <button
          onClick={() => navigate(`/entities/${entityName}/records`)}
          className="btn-ghost text-xs gap-1.5 text-slate-500"
          title="Open full page"
        >
          <ExternalLink className="w-3.5 h-3.5" />
        </button>
        <button
          onClick={() => navigate(`/entities/${entityName}/designer`)}
          className="btn-secondary text-xs gap-1.5"
        >
          <Settings className="w-3.5 h-3.5" />
          Designer
        </button>
        <button
          onClick={() => navigate(`/?entity=${entityName}&view=new`)}
          className="btn-primary text-xs gap-1.5"
        >
          <Plus className="w-3.5 h-3.5" />
          New Record
        </button>
      </div>

      {/* Search */}
      <form onSubmit={handleSearch} className="flex gap-2 mb-4 max-w-md">
        <div className="relative flex-1">
          <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" />
          <input
            className="w-full pl-8 pr-3 py-1.5 text-sm border border-slate-200 rounded-lg focus:outline-none focus:ring-2 focus:ring-brand-500/30 focus:border-brand-400 bg-white"
            placeholder="Search records…"
            value={search}
            onChange={e => setSearch(e.target.value)}
          />
        </div>
        <button type="submit" className="btn-secondary text-xs px-3">Search</button>
        {search && (
          <button
            type="button"
            className="btn-ghost text-xs"
            onClick={() => { setSearch(''); setPage(1); loadData(1, ''); }}
          >
            Clear
          </button>
        )}
      </form>

      {/* Table card */}
      <div className="card flex-1 flex flex-col overflow-hidden">
        {error ? (
          <div className="flex flex-col items-center justify-center flex-1 p-8 text-center">
            <AlertCircle className="w-8 h-8 text-red-400 mb-3" />
            <p className="text-sm text-slate-600 mb-4">{error}</p>
            <button onClick={() => loadData(page, search)} className="btn-secondary text-sm">Retry</button>
          </div>
        ) : loading ? (
          <div className="flex items-center justify-center flex-1">
            <RefreshCw className="w-6 h-6 text-brand-500 animate-spin" />
          </div>
        ) : records.length === 0 ? (
          <div className="flex flex-col items-center justify-center flex-1 text-center p-8">
            <Table2 className="w-10 h-10 text-slate-200 mb-3" />
            <p className="text-sm font-medium text-slate-600 mb-1">No records yet</p>
            <p className="text-xs text-slate-400 mb-4">
              {search ? 'No results match your search.' : 'Create the first record for this entity.'}
            </p>
            <button
              onClick={() => navigate(`/?entity=${entityName}&view=new`)}
              className="btn-primary text-xs"
            >
              <Plus className="w-3.5 h-3.5" /> New Record
            </button>
          </div>
        ) : (
          <>
            <div className="overflow-auto flex-1">
              <table className="w-full text-sm">
                <thead className="bg-slate-50 border-b border-slate-200 sticky top-0 z-10">
                  <tr>
                    {visibleFields.map(f => (
                      <th key={f.id} className="px-4 py-3 text-left text-xs font-medium text-slate-500 uppercase tracking-wide whitespace-nowrap">
                        {f.displayName || f.name}
                      </th>
                    ))}
                    <th className="px-4 py-3 text-right text-xs font-medium text-slate-500 uppercase tracking-wide">
                      Actions
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {records.map((row, i) => {
                    const id = pkField
                      ? String(row[pkField.name] ?? row[pkField.columnName] ?? i)
                      : String(i);
                    return (
                      <tr key={id} className="hover:bg-slate-50 transition-colors group">
                        {visibleFields.map(f => (
                          <td key={f.id} className="px-4 py-3 text-slate-700 whitespace-nowrap">
                            {cellValue(row[f.name] ?? row[f.columnName])}
                          </td>
                        ))}
                        <td className="px-4 py-3 text-right">
                          <div className="flex items-center justify-end gap-1 opacity-0 group-hover:opacity-100 transition-opacity">
                            <button
                              onClick={() => navigate(`/?entity=${entityName}&view=edit&id=${id}`)}
                              className="p-1.5 rounded-lg hover:bg-slate-200 text-slate-400 hover:text-slate-700"
                              title="Edit"
                            >
                              <Edit3 className="w-3.5 h-3.5" />
                            </button>
                            <button
                              onClick={() => handleDelete(id)}
                              disabled={deletingId === id}
                              className="p-1.5 rounded-lg hover:bg-red-100 text-slate-400 hover:text-red-600 disabled:opacity-40"
                              title="Delete"
                            >
                              {deletingId === id
                                ? <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                                : <Trash2 className="w-3.5 h-3.5" />}
                            </button>
                          </div>
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>

            {/* Pagination */}
            {totalPages > 1 && (
              <div className="border-t border-slate-100 px-4 py-2.5 flex items-center justify-between text-xs text-slate-500 shrink-0">
                <span>Page {page} of {totalPages}</span>
                <div className="flex items-center gap-1">
                  <button
                    disabled={page <= 1}
                    onClick={() => changePage(page - 1)}
                    className="p-1 rounded hover:bg-slate-100 disabled:opacity-40"
                  >
                    <ChevronLeft className="w-4 h-4" />
                  </button>
                  {Array.from({ length: Math.min(totalPages, 7) }, (_, i) => {
                    const p = i + 1;
                    return (
                      <button
                        key={p}
                        onClick={() => changePage(p)}
                        className={`w-6 h-6 rounded text-xs font-medium transition-colors ${
                          p === page ? 'bg-brand-600 text-white' : 'hover:bg-slate-100 text-slate-600'
                        }`}
                      >
                        {p}
                      </button>
                    );
                  })}
                  <button
                    disabled={page >= totalPages}
                    onClick={() => changePage(page + 1)}
                    className="p-1 rounded hover:bg-slate-100 disabled:opacity-40"
                  >
                    <ChevronRight className="w-4 h-4" />
                  </button>
                </div>
              </div>
            )}
          </>
        )}
      </div>
    </div>
  );
}
