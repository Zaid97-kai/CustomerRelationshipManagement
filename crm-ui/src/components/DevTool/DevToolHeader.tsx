import { useNavigate } from 'react-router-dom';
import {
  ArrowLeft, Save, Upload, Download, RefreshCw,
  Play, Settings, Database, Layers,
} from 'lucide-react';

interface ActionPlaceholder {
  icon: React.ElementType;
  label: string;
  variant?: 'default' | 'primary' | 'success';
  disabled?: boolean;
}

const ACTIONS: ActionPlaceholder[] = [
  { icon: Save,       label: 'Save',     variant: 'primary' },
  { icon: Play,       label: 'Deploy',   variant: 'success' },
  { icon: RefreshCw,  label: 'Sync DB',  variant: 'default' },
  { icon: Upload,     label: 'Import',   variant: 'default' },
  { icon: Download,   label: 'Export',   variant: 'default' },
  { icon: Database,   label: 'Migrate',  variant: 'default' },
  { icon: Settings,   label: 'Settings', variant: 'default' },
];

interface Props {
  onRefresh?: () => void;
}

export default function DevToolHeader({ onRefresh }: Props) {
  const navigate = useNavigate();

  return (
    <header className="shrink-0 border-b border-slate-200 bg-white">
      {/* Top row: back + title + actions */}
      <div className="flex items-center gap-4 px-5 h-14">
        <button
          onClick={() => navigate('/')}
          className="btn-ghost gap-1.5 text-slate-600"
        >
          <ArrowLeft className="w-4 h-4" />
          Back
        </button>

        <div className="flex items-center gap-2 pl-2 border-l border-slate-200">
          <div className="flex items-center justify-center w-7 h-7 rounded-lg bg-brand-600">
            <Layers className="w-3.5 h-3.5 text-white" />
          </div>
          <div>
            <span className="font-semibold text-slate-800 text-sm">Developer Tool</span>
            <span className="ml-2 text-xs text-slate-400">Schema & Code Generator</span>
          </div>
        </div>

        <div className="flex-1" />

        {/* Action placeholders */}
        <div className="flex items-center gap-1.5">
          {ACTIONS.map(action => {
            const Icon = action.icon;
            return (
              <button
                key={action.label}
                onClick={action.label === 'Sync DB' ? onRefresh : undefined}
                disabled={action.disabled}
                title={action.label}
                className={`inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-medium transition-colors ${
                  action.variant === 'primary'
                    ? 'bg-brand-600 text-white hover:bg-brand-700'
                    : action.variant === 'success'
                    ? 'bg-emerald-600 text-white hover:bg-emerald-700'
                    : 'border border-slate-200 text-slate-600 hover:bg-slate-50'
                }`}
              >
                <Icon className="w-3.5 h-3.5" />
                <span className="hidden sm:inline">{action.label}</span>
              </button>
            );
          })}
        </div>
      </div>
    </header>
  );
}
