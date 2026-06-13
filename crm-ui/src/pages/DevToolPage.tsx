import { useState, useEffect, useCallback } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { Database, Plus, AlertCircle } from 'lucide-react';
import DevToolHeader from '../components/DevTool/DevToolHeader';
import EntitySidebar from '../components/DevTool/EntitySidebar';
import EntityDetail from '../components/DevTool/EntityDetail';
import { metaApi } from '../api/meta';
import type { ApiEntity } from '../types/api';

interface LocationState {
  newEntityId?: string;
}

export default function DevToolPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const newEntityId = (location.state as LocationState | null)?.newEntityId;

  const [entities, setEntities] = useState<ApiEntity[]>([]);
  const [selected, setSelected] = useState<ApiEntity | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Stable reference — no dependency on `selected`; uses functional state update instead.
  // This prevents the useCallback recreation cycle that caused the stack-overflow on first render.
  const loadEntities = useCallback(async (selectId?: string) => {
    setLoading(true);
    setError(null);
    try {
      const data = await metaApi.getAll(true);
      setEntities(data);
      // Functional update keeps the previous selection in sync without capturing it in the closure
      setSelected(prev => {
        const targetId = selectId ?? prev?.id;
        if (targetId) return data.find(e => e.id === targetId) ?? data[0] ?? null;
        return data[0] ?? null;
      });
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load entities');
    } finally {
      setLoading(false);
    }
  }, []); // stable — never recreated

  useEffect(() => {
    // If we navigated here after creating an entity, select it automatically.
    loadEntities(newEntityId);
  }, [loadEntities, newEntityId]);

  async function handleDelete(entity: ApiEntity) {
    if (!confirm(`Delete entity "${entity.name}" and its table "${entity.tableName}"? This cannot be undone.`)) return;
    try {
      await metaApi.delete(entity.name);
      setSelected(null);
      loadEntities();
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Delete failed');
    }
  }

  return (
    <div className="flex flex-col h-screen overflow-hidden bg-white">
      <DevToolHeader onRefresh={loadEntities} />

      <div className="flex flex-1 overflow-hidden">
        <EntitySidebar
          entities={entities}
          selectedId={selected?.id ?? null}
          loading={loading}
          onSelect={setSelected}
          onRefresh={loadEntities}
        />

        {/* Main panel */}
        <main className="flex-1 overflow-y-auto bg-slate-50">
          {error ? (
            <div className="flex flex-col items-center justify-center h-full p-8 text-center">
              <div className="w-16 h-16 rounded-2xl bg-red-50 flex items-center justify-center mb-4">
                <AlertCircle className="w-8 h-8 text-red-400" />
              </div>
              <h3 className="text-base font-semibold text-slate-700 mb-1">Could not connect to API</h3>
              <p className="text-sm text-slate-500 mb-4 max-w-sm">{error}</p>
              <button onClick={() => loadEntities()} className="btn-secondary text-sm">Retry</button>
            </div>
          ) : loading && !selected ? (
            <div className="flex items-center justify-center h-full">
              <div className="w-8 h-8 border-2 border-brand-500 border-t-transparent rounded-full animate-spin" />
            </div>
          ) : !selected ? (
            <div className="flex flex-col items-center justify-center h-full text-center p-8">
              <div className="w-20 h-20 rounded-2xl bg-slate-100 flex items-center justify-center mb-4">
                <Database className="w-10 h-10 text-slate-300" />
              </div>
              <h3 className="text-lg font-semibold text-slate-700 mb-1">Select a Business Object</h3>
              <p className="text-sm text-slate-400 mb-6 max-w-sm">
                Choose an entity from the sidebar to view and edit its schema, or create a new one.
              </p>
              <button onClick={() => navigate('/dev/entities/new')} className="btn-primary">
                <Plus className="w-4 h-4" />
                New Business Object
              </button>
            </div>
          ) : (
            <EntityDetail
              entity={selected}
              onDelete={() => handleDelete(selected)}
              onRefresh={loadEntities}
            />
          )}
        </main>
      </div>
    </div>
  );
}
