import { useSearchParams, useNavigate } from 'react-router-dom';
import Sidebar from '../components/Layout/Sidebar';
import TopBar from '../components/Layout/TopBar';
import RightPanel from '../components/Layout/RightPanel';
import EntityRecordPanel from '../components/Records/EntityRecordPanel';
import RecordFormPanel from '../components/Records/RecordFormPanel';
import { TrendingUp, Users, ShoppingCart, DollarSign, ArrowUpRight, ArrowDownRight } from 'lucide-react';

const STATS = [
  { label: 'Total Revenue',    value: '$124,580', delta: '+12.5%', up: true,  icon: DollarSign },
  { label: 'Active Customers', value: '3,842',    delta: '+8.1%',  up: true,  icon: Users },
  { label: 'New Orders',       value: '642',      delta: '-3.2%',  up: false, icon: ShoppingCart },
  { label: 'Growth Rate',      value: '18.4%',    delta: '+2.4%',  up: true,  icon: TrendingUp },
];

function Dashboard() {
  return (
    <>
      <div className="mb-6">
        <h1 className="text-2xl font-bold text-slate-800">Dashboard</h1>
        <p className="text-slate-500 text-sm mt-1">Welcome back! Here's what's happening today.</p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4 mb-6">
        {STATS.map(stat => {
          const Icon = stat.icon;
          return (
            <div key={stat.label} className="card p-5">
              <div className="flex items-start justify-between">
                <div>
                  <p className="text-xs font-medium text-slate-500 uppercase tracking-wide">{stat.label}</p>
                  <p className="mt-1.5 text-2xl font-bold text-slate-800">{stat.value}</p>
                </div>
                <div className="p-2 rounded-lg bg-brand-50">
                  <Icon className="w-5 h-5 text-brand-600" />
                </div>
              </div>
              <div className="mt-3 flex items-center gap-1 text-xs font-medium">
                {stat.up
                  ? <ArrowUpRight className="w-3.5 h-3.5 text-emerald-500" />
                  : <ArrowDownRight className="w-3.5 h-3.5 text-red-500" />}
                <span className={stat.up ? 'text-emerald-600' : 'text-red-500'}>{stat.delta}</span>
                <span className="text-slate-400 font-normal">vs last month</span>
              </div>
            </div>
          );
        })}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">
        <div className="lg:col-span-2 card p-5">
          <div className="flex items-center justify-between mb-4">
            <h2 className="font-semibold text-slate-800">Recent Activity</h2>
            <button className="btn-ghost text-xs">View all</button>
          </div>
          <div className="space-y-3">
            {[
              { action: 'New customer registered',  entity: 'John Smith',    time: '2 min ago',   type: 'create' },
              { action: 'Order #1042 confirmed',    entity: '$2,450.00',     time: '15 min ago',  type: 'update' },
              { action: 'Invoice sent',             entity: 'Acme Corp',     time: '1 hour ago',  type: 'info' },
              { action: 'Product stock low',        entity: 'Widget Pro X',  time: '3 hours ago', type: 'warn' },
              { action: 'Contract signed',          entity: 'TechStart LLC', time: 'Yesterday',   type: 'create' },
            ].map((item, i) => (
              <div key={i} className="flex items-center gap-3 py-2 border-b border-slate-100 last:border-0">
                <div className={`w-2 h-2 rounded-full shrink-0 ${
                  item.type === 'create' ? 'bg-emerald-500' :
                  item.type === 'update' ? 'bg-brand-500' :
                  item.type === 'warn'   ? 'bg-amber-500'  : 'bg-slate-400'
                }`} />
                <div className="flex-1 min-w-0">
                  <p className="text-sm text-slate-700">{item.action}</p>
                  <p className="text-xs text-slate-400 truncate">{item.entity}</p>
                </div>
                <span className="text-xs text-slate-400 shrink-0">{item.time}</span>
              </div>
            ))}
          </div>
        </div>

        <div className="card p-5">
          <div className="flex items-center justify-between mb-4">
            <h2 className="font-semibold text-slate-800">Top Customers</h2>
            <button className="btn-ghost text-xs">View all</button>
          </div>
          <div className="space-y-3">
            {[
              { name: 'Acme Corp',     value: '$48,200', rank: 1 },
              { name: 'TechStart LLC', value: '$31,500', rank: 2 },
              { name: 'GlobalTech',    value: '$24,800', rank: 3 },
              { name: 'Innovate Inc',  value: '$18,900', rank: 4 },
              { name: 'DataSoft',      value: '$12,400', rank: 5 },
            ].map(c => (
              <div key={c.name} className="flex items-center gap-3">
                <span className="text-xs font-bold text-slate-400 w-4">{c.rank}</span>
                <div className="w-7 h-7 rounded-full bg-brand-100 flex items-center justify-center text-brand-700 text-xs font-bold shrink-0">
                  {c.name[0]}
                </div>
                <div className="flex-1 min-w-0">
                  <p className="text-sm font-medium text-slate-700 truncate">{c.name}</p>
                </div>
                <span className="text-sm font-semibold text-slate-800">{c.value}</span>
              </div>
            ))}
          </div>
        </div>
      </div>
    </>
  );
}

export default function HomePage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const navigate = useNavigate();
  const entityName = searchParams.get('entity');
  const view = searchParams.get('view');
  const recordId = searchParams.get('id') ?? undefined;

  function goToList() {
    if (entityName) {
      setSearchParams({ entity: entityName });
    } else {
      navigate('/');
    }
  }

  function renderMain() {
    if (!entityName) return <Dashboard />;
    if (view === 'new') {
      return (
        <RecordFormPanel
          key={`${entityName}-new`}
          entityName={entityName}
          onBack={goToList}
        />
      );
    }
    if (view === 'edit' && recordId) {
      return (
        <RecordFormPanel
          key={`${entityName}-edit-${recordId}`}
          entityName={entityName}
          recordId={recordId}
          onBack={goToList}
        />
      );
    }
    return <EntityRecordPanel key={entityName} entityName={entityName} />;
  }

  return (
    <div className="flex h-screen overflow-hidden bg-slate-50">
      <Sidebar />

      <div className="flex flex-1 flex-col overflow-hidden">
        <TopBar />

        <div className="flex flex-1 overflow-hidden">
          <main className="flex-1 overflow-y-auto p-6">
            {renderMain()}
          </main>

          <RightPanel />
        </div>
      </div>
    </div>
  );
}
