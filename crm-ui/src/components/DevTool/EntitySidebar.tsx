import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Plus, Search, Database, MoreVertical, RefreshCw } from 'lucide-react';
import type { ApiEntity } from '../../types/api';

interface Props {
  entities: ApiEntity[];
  selectedId: string | null;
  loading: boolean;
  onSelect: (entity: ApiEntity) => void;
  onRefresh: () => void;
}

export default function EntitySidebar({ entities, selectedId, loading, onSelect, onRefresh }: Props) {
  const navigate = useNavigate();
  const [search, setSearch] = useState('');

  const filtered = entities.filter(
    e =>
      e.name.toLowerCase().includes(search.toLowerCase()) ||
      (e.displayName ?? '').toLowerCase().includes(search.toLowerCase()),
  );

  return (
    <aside className="w-64 shrink-0 flex flex-col border-r border-slate-200 bg-slate-50 overflow-hidden">
      {/* Header */}
      <div className="px-3 pt-4 pb-3 border-b border-slate-200 bg-white">
        <div className="flex items-center justify-between mb-3">
          <h2 className="text-sm font-semibold text-slate-700 flex items-center gap-1.5">
            <Database className="w-4 h-4 text-slate-500" />
            Business Objects
            <span className="ml-1 text-xs bg-slate-100 text-slate-500 rounded-full px-1.5 py-0.5 font-normal">
              {entities.length}
            </span>
          </h2>
          <button
            onClick={onRefresh}
            className="p-1 rounded text-slate-400 hover:text-slate-700 hover:bg-slate-100 transition-colors"
            title="Refresh"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${loading ? 'animate-spin' : ''}`} />
          </button>
        </div>

        <div className="relative">
          <Search className="absolute left-2.5 top-1/2 -translate-y-1/2 w-3.5 h-3.5 text-slate-400" />
          <input
            value={search}
            onChange={e => setSearch(e.target.value)}
            placeholder="Filter objects…"
            className="w-full rounded-md border border-slate-200 bg-white pl-8 pr-3 py-1.5 text-xs focus:outline-none focus:ring-2 focus:ring-brand-500/30 focus:border-brand-400"
          />
        </div>
      </div>

      {/* List */}
      <div className="flex-1 overflow-y-auto py-2">
        {loading && entities.length === 0 ? (
          <div className="px-4 py-8 text-center text-xs text-slate-400">
            <RefreshCw className="w-5 h-5 mx-auto mb-2 animate-spin opacity-40" />
            Loading entities…
          </div>
        ) : filtered.length === 0 ? (
          <div className="px-4 py-8 text-center text-xs text-slate-400">
            {search ? 'No matching objects' : 'No entities yet'}
          </div>
        ) : (
          filtered.map(entity => (
            <div
              key={entity.id}
              role="button"
              tabIndex={0}
              onClick={() => onSelect(entity)}
              onKeyDown={e => e.key === 'Enter' && onSelect(entity)}
              className={`group w-full flex items-center gap-2 px-3 py-2.5 text-left transition-colors cursor-pointer ${
                selectedId === entity.id
                  ? 'bg-brand-50 border-r-2 border-brand-600'
                  : 'hover:bg-white'
              }`}
            >
              <div
                className={`w-6 h-6 rounded flex items-center justify-center text-xs font-bold shrink-0 ${
                  selectedId === entity.id ? 'bg-brand-600 text-white' : 'bg-slate-200 text-slate-600'
                }`}
              >
                {entity.name[0]}
              </div>
              <div className="flex-1 min-w-0">
                <p
                  className={`text-xs font-medium truncate ${
                    selectedId === entity.id ? 'text-brand-700' : 'text-slate-700'
                  }`}
                >
                  {entity.displayName || entity.name}
                </p>
                <p className="text-xs text-slate-400 font-mono truncate">{entity.tableName}</p>
              </div>
              <button
                onClick={e => e.stopPropagation()}
                className="opacity-0 group-hover:opacity-100 p-0.5 rounded hover:bg-slate-200 transition-all"
              >
                <MoreVertical className="w-3.5 h-3.5 text-slate-400" />
              </button>
            </div>
          ))
        )}
      </div>

      {/* Add button */}
      <div className="p-3 border-t border-slate-200 bg-white">
        <button
          onClick={() => navigate('/dev/entities/new')}
          className="btn-primary w-full justify-center text-xs"
        >
          <Plus className="w-3.5 h-3.5" />
          New Business Object
        </button>
      </div>
    </aside>
  );
}
