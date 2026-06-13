import { useState } from 'react';
import { NavLink } from 'react-router-dom';
import {
  LayoutDashboard, Users, Package, ShoppingCart, BarChart2,
  Settings, ChevronDown, ChevronRight, Layers, FileText,
  Bell, Tag, Building2, Workflow,
} from 'lucide-react';

interface NavChild {
  label: string;
  path: string;
}
interface NavSection {
  id: string;
  label: string;
  icon: React.ElementType;
  path?: string;
  children?: NavChild[];
}

const NAV: NavSection[] = [
  {
    id: 'dashboard',
    label: 'Dashboard',
    icon: LayoutDashboard,
    path: '/',
  },
  {
    id: 'customers',
    label: 'Customers',
    icon: Users,
    children: [
      { label: 'All Customers', path: '/customers' },
      { label: 'Contacts',      path: '/customers/contacts' },
      { label: 'Segments',      path: '/customers/segments' },
    ],
  },
  {
    id: 'products',
    label: 'Products',
    icon: Package,
    children: [
      { label: 'Catalog',    path: '/products' },
      { label: 'Categories', path: '/products/categories' },
      { label: 'Inventory',  path: '/products/inventory' },
    ],
  },
  {
    id: 'orders',
    label: 'Orders',
    icon: ShoppingCart,
    children: [
      { label: 'All Orders', path: '/orders' },
      { label: 'Invoices',   path: '/orders/invoices' },
    ],
  },
  {
    id: 'marketing',
    label: 'Marketing',
    icon: Tag,
    children: [
      { label: 'Campaigns', path: '/marketing/campaigns' },
      { label: 'Templates', path: '/marketing/templates' },
    ],
  },
  {
    id: 'reports',
    label: 'Reports',
    icon: BarChart2,
    children: [
      { label: 'Sales',      path: '/reports/sales' },
      { label: 'Customers',  path: '/reports/customers' },
      { label: 'Activities', path: '/reports/activities' },
    ],
  },
  {
    id: 'workflow',
    label: 'Workflows',
    icon: Workflow,
    children: [
      { label: 'Automations', path: '/workflows' },
      { label: 'Tasks',       path: '/workflows/tasks' },
    ],
  },
  {
    id: 'documents',
    label: 'Documents',
    icon: FileText,
    path: '/documents',
  },
  {
    id: 'notifications',
    label: 'Notifications',
    icon: Bell,
    path: '/notifications',
  },
  {
    id: 'company',
    label: 'Company',
    icon: Building2,
    children: [
      { label: 'Profile',      path: '/company' },
      { label: 'Departments',  path: '/company/departments' },
      { label: 'Users',        path: '/company/users' },
    ],
  },
  {
    id: 'settings',
    label: 'Settings',
    icon: Settings,
    path: '/settings',
  },
];

export default function Sidebar() {
  const [open, setOpen] = useState<Record<string, boolean>>({ customers: true });

  const toggle = (id: string) => setOpen(prev => ({ ...prev, [id]: !prev[id] }));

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
        {NAV.map(item => {
          const Icon = item.icon;
          const isOpen = !!open[item.id];

          if (!item.children) {
            return (
              <NavLink
                key={item.id}
                to={item.path!}
                end
                className={({ isActive }) =>
                  `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-colors ${
                    isActive
                      ? 'bg-sidebar-active text-white font-medium'
                      : 'text-sidebar-text hover:bg-sidebar-hover hover:text-white'
                  }`
                }
              >
                <Icon className="w-4 h-4 shrink-0" />
                {item.label}
              </NavLink>
            );
          }

          return (
            <div key={item.id}>
              <button
                onClick={() => toggle(item.id)}
                className="flex w-full items-center gap-3 rounded-lg px-3 py-2 text-sm text-sidebar-text hover:bg-sidebar-hover hover:text-white transition-colors"
              >
                <Icon className="w-4 h-4 shrink-0" />
                <span className="flex-1 text-left">{item.label}</span>
                {isOpen
                  ? <ChevronDown className="w-3.5 h-3.5 opacity-60" />
                  : <ChevronRight className="w-3.5 h-3.5 opacity-60" />
                }
              </button>
              {isOpen && (
                <div className="ml-7 mt-0.5 space-y-0.5 border-l border-sidebar-border pl-3">
                  {item.children.map(child => (
                    <NavLink
                      key={child.path}
                      to={child.path}
                      className={({ isActive }) =>
                        `block rounded-md px-2 py-1.5 text-xs transition-colors ${
                          isActive
                            ? 'text-white font-medium'
                            : 'text-sidebar-text hover:text-white'
                        }`
                      }
                    >
                      {child.label}
                    </NavLink>
                  ))}
                </div>
              )}
            </div>
          );
        })}
      </nav>

      {/* Bottom */}
      <div className="px-3 pb-4 border-t border-sidebar-border pt-3">
        <p className="px-3 text-xs text-sidebar-heading">Low-code CRM System</p>
      </div>
    </aside>
  );
}
