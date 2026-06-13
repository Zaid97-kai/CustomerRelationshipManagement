import { useState, useEffect } from 'react';
import { NavLink, useNavigate } from 'react-router-dom';
import {
  LayoutDashboard, Settings, ChevronDown, ChevronRight, Layers,
  Users, Building2, ShoppingCart, Package, Tag, BarChart2,
  FileText, Briefcase, Star, Globe, Phone, Mail, Calendar,
  Truck, Wallet, ClipboardList, Database, Workflow, ListChecks,
  Code2,
} from 'lucide-react';
import { workspaceApi } from '../../api/workspace';
import type { WorkspaceConfig } from '../../types/workspace';

// ── Icon resolver ────────────────────────────────────────────────────────────

const ICON_MAP: Record<string, React.ElementType> = {
  Users, Building2, ShoppingCart, Package, Tag, BarChart2, FileText,
  Briefcase, Star, Globe, Phone, Mail, Calendar, Truck, Wallet,
  ClipboardList, Layers, Database, Settings, Workflow, ListChecks,
};

function DynIcon({ name, className }: { name: string; className?: string }) {
  const Icon = ICON_MAP[name] ?? Layers;
  return <Icon className={className} />;
}

// ── Static nav items (always visible) ───────────────────────────────────────

const STATIC_BOTTOM = [
  { id: 'settings', label: 'Settings', icon: Settings, path: '/settings' },
];

// ── Component ────────────────────────────────────────────────────────────────

export default function Sidebar() {
  const navigate = useNavigate();
  const [open, setOpen] = useState<Record<string, boolean>>({});
  const [workspace, setWorkspace] = useState<WorkspaceConfig | null>(null);

  useEffect(() => {
    workspaceApi.get()
      .then(cfg => {
        setWorkspace(cfg);
        // Auto-expand first section
        if (cfg.sections.length > 0) {
          setOpen({ [cfg.sections[0].id]: true });
        }
      })
      .catch(() => { /* sidebar degrades gracefully */ });
  }, []);

  const toggle = (id: string) =>
    setOpen(prev => ({ ...prev, [id]: !prev[id] }));

  return (
    <aside className="flex flex-col w-64 min-h-screen bg-sidebar-bg border-r border-sidebar-border select-none">
      {/* Logo */}
      <div className="flex items-center gap-3 px-5 py-5 border-b border-sidebar-border">
        <div className="flex items-center justify-center w-8 h-8 rounded-lg bg-brand-600">
          <Layers className="w-4 h-4 text-white" />
        </div>
        <div>
          <span className="text-white font-semibold text-sm leading-none">CRM Platform</span>
          <span className="block text-sidebar-heading text-xs mt-0.5">v0.1.0</span>
        </div>
      </div>

      {/* Nav */}
      <nav className="flex-1 overflow-y-auto py-4 px-3 space-y-0.5">

        {/* Dashboard — always first */}
        <NavLink
          to="/"
          end
          className={({ isActive }) =>
            `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-colors ${
              isActive
                ? 'bg-sidebar-active text-white font-medium'
                : 'text-sidebar-text hover:bg-sidebar-hover hover:text-white'
            }`
          }
        >
          <LayoutDashboard className="w-4 h-4 shrink-0" />
          Dashboard
        </NavLink>

        {/* Dynamic workspace sections */}
        {(workspace?.sections ?? []).map(section => {
          const isOpen = !!open[section.id];
          return (
            <div key={section.id}>
              <button
                onClick={() => toggle(section.id)}
                className="flex w-full items-center gap-3 rounded-lg px-3 py-2 text-sm text-sidebar-text hover:bg-sidebar-hover hover:text-white transition-colors"
              >
                <DynIcon name={section.icon} className="w-4 h-4 shrink-0" />
                <span className="flex-1 text-left">{section.label}</span>
                {isOpen
                  ? <ChevronDown className="w-3.5 h-3.5 opacity-60" />
                  : <ChevronRight className="w-3.5 h-3.5 opacity-60" />
                }
              </button>
              {isOpen && section.items.length > 0 && (
                <div className="ml-7 mt-0.5 space-y-0.5 border-l border-sidebar-border pl-3">
                  {section.items.map(item => (
                    <NavLink
                      key={item.id}
                      to={`/?entity=${item.entityName}`}
                      className={({ isActive }) =>
                        `block rounded-md px-2 py-1.5 text-xs transition-colors ${
                          isActive
                            ? 'text-white font-medium'
                            : 'text-sidebar-text hover:text-white'
                        }`
                      }
                    >
                      {item.label}
                    </NavLink>
                  ))}
                </div>
              )}
            </div>
          );
        })}

        {/* Divider before static bottom items */}
        <div className="my-2 border-t border-sidebar-border" />

        {STATIC_BOTTOM.map(item => (
          <NavLink
            key={item.id}
            to={item.path}
            end
            className={({ isActive }) =>
              `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-colors ${
                isActive
                  ? 'bg-sidebar-active text-white font-medium'
                  : 'text-sidebar-text hover:bg-sidebar-hover hover:text-white'
              }`
            }
          >
            <item.icon className="w-4 h-4 shrink-0" />
            {item.label}
          </NavLink>
        ))}
      </nav>

      {/* Bottom: developer tools shortcut */}
      <div className="px-3 pb-4 border-t border-sidebar-border pt-3 space-y-1">
        <button
          onClick={() => navigate('/dev')}
          className="flex items-center gap-2 w-full rounded-lg px-3 py-2 text-xs text-sidebar-heading hover:text-white hover:bg-sidebar-hover transition-colors"
        >
          <Code2 className="w-3.5 h-3.5" />
          Developer Tools
        </button>
        <button
          onClick={() => navigate('/dev/workspace')}
          className="flex items-center gap-2 w-full rounded-lg px-3 py-2 text-xs text-sidebar-heading hover:text-white hover:bg-sidebar-hover transition-colors"
        >
          <ListChecks className="w-3.5 h-3.5" />
          Workspace Designer
        </button>
      </div>
    </aside>
  );
}
