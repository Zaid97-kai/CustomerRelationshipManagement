import { useNavigate } from 'react-router-dom';
import { Code2, Zap, BookOpen, HelpCircle, ExternalLink } from 'lucide-react';

const QUICK_LINKS = [
  { icon: Code2,     label: 'Developer Tool',  path: '/dev',          highlight: true },
  { icon: Zap,       label: 'API Reference',   path: '#api',          highlight: false },
  { icon: BookOpen,  label: 'Documentation',   path: '#docs',         highlight: false },
  { icon: HelpCircle,label: 'Support',         path: '#support',      highlight: false },
];

export default function RightPanel() {
  const navigate = useNavigate();

  return (
    <aside className="w-64 shrink-0 flex flex-col gap-4 py-5 px-4 border-l border-slate-200 bg-white overflow-y-auto">
      {/* Quick actions */}
      <div>
        <h3 className="text-xs font-semibold text-slate-400 uppercase tracking-wider mb-3">Quick Actions</h3>
        <div className="space-y-1.5">
          {QUICK_LINKS.map(link => {
            const Icon = link.icon;
            return (
              <button
                key={link.label}
                onClick={() => link.path.startsWith('/') && navigate(link.path)}
                className={`flex w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm transition-colors ${
                  link.highlight
                    ? 'bg-brand-600 text-white hover:bg-brand-700 shadow-sm font-medium'
                    : 'text-slate-600 hover:bg-slate-100'
                }`}
              >
                <Icon className="w-4 h-4 shrink-0" />
                <span className="flex-1 text-left">{link.label}</span>
                {!link.highlight && <ExternalLink className="w-3 h-3 opacity-40" />}
              </button>
            );
          })}
        </div>
      </div>

      {/* System status */}
      <div>
        <h3 className="text-xs font-semibold text-slate-400 uppercase tracking-wider mb-3">System</h3>
        <div className="card p-3 space-y-2.5">
          {[
            { label: 'API Server',   ok: true },
            { label: 'Database',     ok: true },
            { label: 'Code Engine',  ok: true },
          ].map(s => (
            <div key={s.label} className="flex items-center justify-between text-sm">
              <span className="text-slate-600">{s.label}</span>
              <span className={`inline-flex items-center gap-1 text-xs font-medium ${s.ok ? 'text-emerald-600' : 'text-red-500'}`}>
                <span className={`w-1.5 h-1.5 rounded-full ${s.ok ? 'bg-emerald-500' : 'bg-red-500'}`} />
                {s.ok ? 'Online' : 'Offline'}
              </span>
            </div>
          ))}
        </div>
      </div>

      {/* Recent activity */}
      <div>
        <h3 className="text-xs font-semibold text-slate-400 uppercase tracking-wider mb-3">Recent</h3>
        <div className="space-y-2">
          {[
            { text: 'Entity "Customer" updated', time: '2m ago' },
            { text: 'Schema migration applied', time: '1h ago' },
            { text: 'New entity "Invoice" created', time: '3h ago' },
          ].map((item, i) => (
            <div key={i} className="text-xs">
              <p className="text-slate-700">{item.text}</p>
              <p className="text-slate-400 mt-0.5">{item.time}</p>
            </div>
          ))}
        </div>
      </div>
    </aside>
  );
}
