import { useState } from 'react';
import {
  architectureMarkdown,
  devLogMarkdown,
  readmeMarkdown,
  statusMarkdown,
} from '../data/repoFiles';

const DOC_TABS = [
  { id: 'status', label: 'PROJECT_STATUS.md', content: statusMarkdown },
  { id: 'devlog', label: 'DEVELOPMENT_LOG.md', content: devLogMarkdown },
  { id: 'arch', label: 'ARCHITECTURE.md', content: architectureMarkdown },
  { id: 'readme', label: 'README.md', content: readmeMarkdown },
] as const;

export function DocsView() {
  const [activeId, setActiveId] = useState<(typeof DOC_TABS)[number]['id']>('status');
  const active = DOC_TABS.find((d) => d.id === activeId) ?? DOC_TABS[0];

  return (
    <div className="space-y-5">
      <div className="border-b border-slate-800 pb-5">
        <h1 className="text-xl font-semibold text-slate-50">Persistent Memory & Docs</h1>
        <p className="mt-1 text-xs text-slate-400">
          Live contents read from the repository root markdown records.
        </p>
      </div>

      <div className="flex flex-wrap items-center gap-1 rounded-lg border border-slate-800 bg-[#111827] p-1 w-fit">
        {DOC_TABS.map((tab) => (
          <button
            key={tab.id}
            type="button"
            onClick={() => setActiveId(tab.id)}
            className={`rounded-md px-3 py-1.5 font-mono text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
              activeId === tab.id ? 'bg-slate-800 text-slate-50' : 'text-slate-400 hover:text-slate-200'
            }`}
          >
            {tab.label}
          </button>
        ))}
      </div>

      <article className="rounded-lg border border-slate-800 bg-[#0d121c] p-5 sm:p-6 overflow-x-auto">
        <pre className="whitespace-pre-wrap font-mono text-xs leading-6 text-slate-200">
          {active.content}
        </pre>
      </article>
    </div>
  );
}
