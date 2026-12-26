import {
  BookOpen,
  Check,
  CheckSquare,
  Copy,
  Cpu,
  FolderTree,
  LayoutDashboard,
  Menu,
  X,
} from 'lucide-react';
import { useState } from 'react';
import { ArchitectureView } from './components/ArchitectureView';
import { DocsView } from './components/DocsView';
import { ExplorerView } from './components/ExplorerView';
import { OverviewView } from './components/OverviewView';
import { TodoView } from './components/TodoView';
import { NEXT_STAGE_COMMAND, unityVersion } from './data/repoFiles';

type TabId = 'overview' | 'explorer' | 'todo' | 'architecture' | 'docs';

const NAV_ITEMS: Array<{ id: TabId; label: string; icon: typeof LayoutDashboard }> = [
  { id: 'overview', label: 'Overview', icon: LayoutDashboard },
  { id: 'explorer', label: 'Project Explorer', icon: FolderTree },
  { id: 'todo', label: 'Task Checklist', icon: CheckSquare },
  { id: 'architecture', label: 'Architecture', icon: Cpu },
  { id: 'docs', label: 'Dev Log & Docs', icon: BookOpen },
];

export default function App() {
  const [activeTab, setActiveTab] = useState<TabId>('overview');
  const [selectedFilePath, setSelectedFilePath] = useState(
    'Assets/_Project/Editor/ProjectBootstrapValidator.cs',
  );
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [copiedHeader, setCopiedHeader] = useState(false);

  const openFile = (path: string) => {
    setSelectedFilePath(path);
    setActiveTab('explorer');
    setMobileMenuOpen(false);
  };

  const navigate = (tab: TabId) => {
    setActiveTab(tab);
    setMobileMenuOpen(false);
  };

  const copyStageCommand = async () => {
    try {
      await navigator.clipboard.writeText(NEXT_STAGE_COMMAND);
      setCopiedHeader(true);
      window.setTimeout(() => setCopiedHeader(false), 1800);
    } catch {
      setCopiedHeader(false);
    }
  };

  const activeLabel = NAV_ITEMS.find((n) => n.id === activeTab)?.label ?? 'Overview';

  return (
    <div className="min-h-screen bg-[#0b0f17] text-slate-100 flex">
      {/* Desktop Sidebar */}
      <aside className="hidden md:flex md:w-60 md:flex-col md:border-r md:border-slate-800 md:bg-[#0e1420] shrink-0">
        <div className="flex h-14 items-center border-b border-slate-800 px-5">
          <span className="font-display text-base font-bold tracking-tight text-slate-50 whitespace-nowrap">
            VELOCITY X
          </span>
        </div>

        <nav className="flex-1 space-y-1 p-3" aria-label="Workspace navigation">
          {NAV_ITEMS.map(({ id, label, icon: Icon }) => {
            const active = activeTab === id;
            return (
              <button
                key={id}
                type="button"
                onClick={() => navigate(id)}
                className={`flex w-full items-center gap-2.5 rounded-md px-3 py-2 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                  active
                    ? 'bg-slate-800 text-slate-50'
                    : 'text-slate-400 hover:bg-slate-800/40 hover:text-slate-200'
                }`}
              >
                <Icon className="h-4 w-4 shrink-0" aria-hidden="true" />
                {label}
              </button>
            );
          })}
        </nav>

        <div className="border-t border-slate-800 p-4 text-[11px] leading-relaxed text-slate-500 tabular-nums">
          <p className="text-slate-300 font-medium">Unity {unityVersion}</p>
          <p>URP 17 · Android ARM64</p>
        </div>
      </aside>

      {/* Mobile Drawer */}
      {mobileMenuOpen ? (
        <div className="fixed inset-0 z-40 flex md:hidden">
          <div className="fixed inset-0 bg-black/60" onClick={() => setMobileMenuOpen(false)} />
          <div className="relative z-50 flex w-64 flex-col bg-[#0e1420] border-r border-slate-800">
            <div className="flex h-14 items-center justify-between border-b border-slate-800 px-4">
              <span className="font-display text-base font-bold text-slate-50">VELOCITY X</span>
              <button
                type="button"
                onClick={() => setMobileMenuOpen(false)}
                aria-label="Close navigation menu"
                className="rounded-md p-1.5 text-slate-400 hover:bg-slate-800 hover:text-slate-100"
              >
                <X className="h-4 w-4" aria-hidden="true" />
              </button>
            </div>
            <nav className="space-y-1 p-3" aria-label="Mobile workspace navigation">
              {NAV_ITEMS.map(({ id, label, icon: Icon }) => (
                <button
                  key={id}
                  type="button"
                  onClick={() => navigate(id)}
                  className={`flex w-full items-center gap-2.5 rounded-md px-3 py-2.5 text-sm font-medium ${
                    activeTab === id
                      ? 'bg-slate-800 text-slate-50'
                      : 'text-slate-400 hover:bg-slate-800/40 hover:text-slate-200'
                  }`}
                >
                  <Icon className="h-4 w-4 shrink-0" aria-hidden="true" />
                  {label}
                </button>
              ))}
            </nav>
          </div>
        </div>
      ) : null}

      {/* Main Content Shell */}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-14 items-center justify-between gap-4 border-b border-slate-800 bg-[#0b0f17] px-4 sm:px-6 shrink-0">
          <div className="flex min-w-0 items-center gap-3">
            <button
              type="button"
              onClick={() => setMobileMenuOpen(true)}
              aria-label="Open navigation menu"
              className="rounded-md p-1.5 text-slate-400 hover:bg-slate-800 hover:text-slate-100 md:hidden"
            >
              <Menu className="h-4 w-4" aria-hidden="true" />
            </button>
            <div className="flex items-center gap-2 text-xs text-slate-400 truncate">
              <span className="hidden sm:inline">Stage 0</span>
              <span className="hidden sm:inline" aria-hidden="true">
                /
              </span>
              <span className="font-medium text-slate-100 truncate">{activeLabel}</span>
            </div>
          </div>

          <button
            type="button"
            onClick={copyStageCommand}
            className="inline-flex items-center gap-1.5 rounded-md border border-slate-700 bg-[#111827] px-3 py-1.5 text-xs font-medium text-slate-100 hover:bg-slate-800 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
          >
            {copiedHeader ? (
              <>
                <Check className="h-3.5 w-3.5 text-emerald-400" aria-hidden="true" />
                Copied
              </>
            ) : (
              <>
                <Copy className="h-3.5 w-3.5" aria-hidden="true" />
                Copy Stage 1
              </>
            )}
          </button>
        </header>

        <main className="flex-1 overflow-y-auto px-4 py-6 sm:px-8 sm:py-8">
          <div className="mx-auto max-w-6xl">
            {activeTab === 'overview' && (
              <OverviewView onOpenFile={openFile} onNavigate={navigate} />
            )}
            {activeTab === 'explorer' && (
              <ExplorerView
                selectedPath={selectedFilePath}
                onSelectPath={setSelectedFilePath}
              />
            )}
            {activeTab === 'todo' && <TodoView />}
            {activeTab === 'architecture' && <ArchitectureView />}
            {activeTab === 'docs' && <DocsView />}
          </div>
        </main>
      </div>
    </div>
  );
}
