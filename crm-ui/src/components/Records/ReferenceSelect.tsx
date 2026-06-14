import { useState, useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import { ChevronDown, Search, X, Link2 } from 'lucide-react';
import { dataApi } from '../../api/data';
import { metaApi } from '../../api/meta';
import type { ApiField } from '../../types/api';

interface Column { name: string; columnName: string; label: string; }

function cellText(v: unknown): string {
  if (v === null || v === undefined || v === '') return '—';
  if (typeof v === 'boolean') return v ? 'Yes' : 'No';
  const s = String(v);
  return s.length === 36 && s.includes('-') ? s.slice(0, 8) + '…' : s;
}

interface Props {
  referenceEntityName: string;
  value: unknown;
  onChange: (value: unknown) => void;
  required?: boolean;
  disabled?: boolean;
}

export default function ReferenceSelect({
  referenceEntityName, value, onChange, required, disabled,
}: Props) {
  const [open, setOpen] = useState(false);
  const [search, setSearch] = useState('');
  const [records, setRecords] = useState<Record<string, unknown>[]>([]);
  const [columns, setColumns] = useState<Column[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(false);
  // Portal panel position derived from trigger rect
  const [panelStyle, setPanelStyle] = useState<React.CSSProperties>({});

  const triggerRef = useRef<HTMLButtonElement>(null);
  const panelRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);

  // Load entity metadata + records once
  useEffect(() => {
    if (!referenceEntityName) return;
    setLoading(true);
    setError(false);
    Promise.all([
      metaApi.get(referenceEntityName),
      dataApi.getAll(referenceEntityName, { page: 1, pageSize: 200 }),
    ])
      .then(([entity, data]) => {
        let displayCols: ApiField[];
        if (entity.displayValueFieldName) {
          // Use the explicitly configured display field as the primary column
          const pinned = entity.fields.find(f => f.name === entity.displayValueFieldName);
          const rest = entity.fields
            .filter(f => !f.isPrimaryKey && !f.isForeignKey && f.name !== entity.displayValueFieldName)
            .sort((a, b) => a.displayOrder - b.displayOrder)
            .slice(0, 3);
          displayCols = pinned ? [pinned, ...rest] : rest;
        } else {
          displayCols = entity.fields
            .filter(f => !f.isPrimaryKey && !f.isForeignKey)
            .sort((a, b) => a.displayOrder - b.displayOrder)
            .slice(0, 4);
        }
        setColumns(
          displayCols.length > 0
            ? displayCols.map(f => ({ name: f.name, columnName: f.columnName, label: f.displayName || f.name }))
            : [{ name: 'Id', columnName: 'Id', label: 'ID' }],
        );
        setRecords(data.items);
      })
      .catch(() => setError(true))
      .finally(() => setLoading(false));
  }, [referenceEntityName]);

  // Compute panel position each time it opens
  useEffect(() => {
    if (!open || !triggerRef.current) return;
    const rect = triggerRef.current.getBoundingClientRect();
    setPanelStyle({
      position: 'fixed',
      top: rect.bottom + 6,
      left: rect.left,
      width: Math.max(rect.width, 320),
      zIndex: 9999,
    });
    setTimeout(() => searchRef.current?.focus(), 0);
  }, [open]);

  // Close on outside click or scroll
  useEffect(() => {
    if (!open) return;
    const close = (e: MouseEvent) => {
      if (
        panelRef.current && !panelRef.current.contains(e.target as Node) &&
        triggerRef.current && !triggerRef.current.contains(e.target as Node)
      ) {
        setOpen(false);
      }
    };
    const closeOnScroll = () => setOpen(false);
    document.addEventListener('mousedown', close);
    document.addEventListener('scroll', closeOnScroll, true);
    return () => {
      document.removeEventListener('mousedown', close);
      document.removeEventListener('scroll', closeOnScroll, true);
    };
  }, [open]);

  const selectedRecord = value
    ? records.find(r => String(r['Id']) === String(value))
    : undefined;

  function selectedLabel(): string {
    if (!selectedRecord) return '';
    // columns[0] is always the display value field (pinned or first)
    const first = columns[0];
    if (!first) return String(selectedRecord['Id']).slice(0, 8) + '…';
    const v = selectedRecord[first.columnName];
    return v !== null && v !== undefined && v !== '' ? String(v) : String(selectedRecord['Id']).slice(0, 8) + '…';
  }

  const filtered = search.trim()
    ? records.filter(r =>
        Object.values(r).some(v =>
          String(v ?? '').toLowerCase().includes(search.toLowerCase()),
        ),
      )
    : records;

  function handleSelect(id: unknown) {
    onChange(id);
    setOpen(false);
    setSearch('');
  }

  function handleClear(e: React.MouseEvent) {
    e.stopPropagation();
    onChange(null);
  }

  const triggerBase =
    'w-full flex items-center gap-2 rounded-lg border px-3 py-2 text-sm text-left ' +
    'focus:outline-none focus:ring-2 focus:ring-brand-500/30 transition-colors';

  const panel = open && !disabled && createPortal(
    <div
      ref={panelRef}
      style={panelStyle}
      className="bg-white border border-slate-200 rounded-xl shadow-xl flex flex-col overflow-hidden"
    >
      {/* Search bar */}
      <div className="p-2 border-b border-slate-100 flex items-center gap-2">
        <Search className="w-3.5 h-3.5 text-slate-400 shrink-0" />
        <input
          ref={searchRef}
          className="flex-1 text-sm text-slate-700 outline-none placeholder:text-slate-300"
          placeholder={`Search ${referenceEntityName}…`}
          value={search}
          onChange={e => setSearch(e.target.value)}
        />
        {search && (
          <button type="button" onClick={() => setSearch('')} className="text-slate-300 hover:text-slate-500">
            <X className="w-3.5 h-3.5" />
          </button>
        )}
      </div>

      {/* Column headers */}
      {columns.length > 0 && filtered.length > 0 && (
        <div
          className="grid gap-x-3 px-3 py-1.5 bg-slate-50 border-b border-slate-100 text-xs font-medium text-slate-400 uppercase tracking-wide"
          style={{ gridTemplateColumns: `repeat(${columns.length}, minmax(0, 1fr))` }}
        >
          {columns.map(col => (
            <span key={col.name} className="truncate">{col.label}</span>
          ))}
        </div>
      )}

      {/* Record list */}
      <div className="overflow-y-auto max-h-64">
        {!required && (
          <button
            type="button"
            className="w-full text-left px-3 py-2 text-sm text-slate-400 hover:bg-slate-50 border-b border-slate-100 italic"
            onClick={() => handleSelect(null)}
          >
            — none —
          </button>
        )}

        {loading && (
          <div className="px-3 py-4 text-sm text-slate-400 text-center">Loading records…</div>
        )}

        {!loading && error && (
          <div className="px-3 py-4 text-sm text-red-500 text-center">
            Failed to load {referenceEntityName} records
          </div>
        )}

        {!loading && !error && filtered.length === 0 && (
          <div className="px-3 py-4 text-sm text-slate-400 text-center">
            {search ? 'No records match your search' : 'No records found'}
          </div>
        )}

        {!loading && !error && filtered.map(rec => {
          const isSelected = String(rec['Id']) === String(value);
          return (
            <button
              key={String(rec['Id'])}
              type="button"
              className={`w-full text-left grid gap-x-3 px-3 py-2 text-sm transition-colors ${
                isSelected ? 'bg-brand-50 text-brand-700' : 'text-slate-700 hover:bg-slate-50'
              }`}
              style={{ gridTemplateColumns: `repeat(${columns.length}, minmax(0, 1fr))` }}
              onClick={() => handleSelect(rec['Id'])}
            >
              {columns.map(col => (
                <span key={col.name} className="truncate">{cellText(rec[col.columnName])}</span>
              ))}
            </button>
          );
        })}
      </div>

      {/* Footer */}
      {!loading && !error && (
        <div className="px-3 py-1.5 border-t border-slate-100 text-xs text-slate-400">
          {filtered.length} of {records.length} record{records.length !== 1 ? 's' : ''}
        </div>
      )}
    </div>,
    document.body,
  );

  return (
    <div className="relative">
      <button
        ref={triggerRef}
        type="button"
        disabled={disabled}
        onClick={() => setOpen(o => !o)}
        className={`${triggerBase} ${
          open
            ? 'border-brand-400 ring-2 ring-brand-500/30 bg-white'
            : 'border-slate-200 bg-white hover:border-slate-300'
        } ${disabled ? 'bg-slate-50 text-slate-400 cursor-not-allowed' : ''}`}
      >
        <Link2 className="w-3.5 h-3.5 text-slate-400 shrink-0" />
        {loading ? (
          <span className="text-slate-400 flex-1">Loading…</span>
        ) : error ? (
          <span className="text-red-500 flex-1">Failed to load records</span>
        ) : selectedRecord ? (
          <span className="flex-1 truncate text-slate-800">{selectedLabel()}</span>
        ) : (
          <span className="flex-1 text-slate-300">Select {referenceEntityName}…</span>
        )}
        <span className="flex items-center gap-1 ml-auto shrink-0">
          {selectedRecord && !disabled && (
            <span
              role="button"
              tabIndex={0}
              onClick={handleClear}
              onKeyDown={e => e.key === 'Enter' && handleClear(e as unknown as React.MouseEvent)}
              className="p-0.5 rounded hover:bg-slate-100 text-slate-400 hover:text-slate-600"
            >
              <X className="w-3 h-3" />
            </span>
          )}
          <ChevronDown className={`w-4 h-4 text-slate-400 transition-transform ${open ? 'rotate-180' : ''}`} />
        </span>
      </button>

      {/* Hidden native select for required validation */}
      <select
        className="sr-only"
        value={value === null || value === undefined ? '' : String(value)}
        onChange={() => {}}
        required={required}
        tabIndex={-1}
        aria-hidden
      >
        <option value="" />
        {records.map(r => (
          <option key={String(r['Id'])} value={String(r['Id'])} />
        ))}
      </select>

      {panel}
    </div>
  );
}
