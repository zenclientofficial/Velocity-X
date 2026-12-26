import { Check, Copy, Download, Search } from 'lucide-react';
import { useMemo, useState } from 'react';
import { repoFiles } from '../data/repoFiles';
import { formatByteSize, type FileEntry } from '../utils/projectParsers';

interface ExplorerViewProps {
  selectedPath: string;
  onSelectPath: (path: string) => void;
}

const CATEGORIES: Array<'ALL' | FileEntry['category']> = [
  'ALL',
  'C# Runtime',
  'C# Editor',
  'C# Tests',
  'Unity Config',
  'Documentation',
];

export function ExplorerView({ selectedPath, onSelectPath }: ExplorerViewProps) {
  const [query, setQuery] = useState('');
  const [category, setCategory] = useState<'ALL' | FileEntry['category']>('ALL');
  const [copied, setCopied] = useState(false);

  const filteredFiles = useMemo(() => {
    const q = query.trim().toLowerCase();
    return repoFiles.filter((file) => {
      if (category !== 'ALL' && file.category !== category) return false;
      if (q && !file.path.toLowerCase().includes(q) && !file.content.toLowerCase().includes(q)) {
        return false;
      }
      return true;
    });
  }, [query, category]);

  const activeFile =
    repoFiles.find((f) => f.path === selectedPath) ?? filteredFiles[0] ?? repoFiles[0];

  const lines = useMemo(() => (activeFile ? activeFile.content.split(/\r?\n/) : []), [activeFile]);

  const handleCopy = async () => {
    if (!activeFile) return;
    try {
      await navigator.clipboard.writeText(activeFile.content);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 1600);
    } catch {
      setCopied(false);
    }
  };

  const handleDownload = () => {
    if (!activeFile) return;
    const blob = new Blob([activeFile.content], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = activeFile.name;
    a.click();
    URL.revokeObjectURL(url);
  };

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-xl font-semibold text-slate-50">Project File Explorer</h1>
          <p className="mt-0.5 text-xs text-slate-400 tabular-nums">
            Showing {filteredFiles.length} of {repoFiles.length} indexed Unity 6 LTS files
          </p>
        </div>

        <div className="relative w-full sm:w-72">
          <Search
            className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-slate-500"
            aria-hidden="true"
          />
          <input
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Filter path or source text..."
            aria-label="Filter project files"
            className="w-full rounded-md border border-slate-800 bg-[#111827] py-2 pl-9 pr-3 text-xs text-slate-100 placeholder:text-slate-500 focus:border-amber-500 focus:outline-none"
          />
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-1 rounded-lg bg-[#111827] p-1 border border-slate-800 w-fit">
        {CATEGORIES.map((cat) => (
          <button
            key={cat}
            type="button"
            onClick={() => setCategory(cat)}
            className={`rounded-md px-3 py-1.5 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
              category === cat
                ? 'bg-slate-800 text-slate-50'
                : 'text-slate-400 hover:text-slate-200'
            }`}
          >
            {cat === 'ALL' ? 'All files' : cat}
          </button>
        ))}
      </div>

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-12 items-stretch">
        <div className="rounded-lg border border-slate-800 bg-[#111827] lg:col-span-4 flex flex-col overflow-hidden lg:h-[640px]">
          <div className="border-b border-slate-800 px-4 py-2.5 text-xs font-medium text-slate-400 shrink-0">
            Repository tree
          </div>
          {filteredFiles.length === 0 ? (
            <div className="p-6 text-center">
              <p className="text-sm text-slate-300">No files match your filter.</p>
              <button
                type="button"
                onClick={() => {
                  setQuery('');
                  setCategory('ALL');
                }}
                className="mt-3 rounded-md border border-slate-700 px-3 py-1.5 text-xs font-medium text-slate-200 hover:bg-slate-800 transition-colors cursor-pointer"
              >
                Reset filters
              </button>
            </div>
          ) : (
            <div className="max-h-72 lg:max-h-none flex-1 min-h-0 overflow-y-auto divide-y divide-slate-800/60">
              {filteredFiles.map((file) => {
                const isSelected = activeFile?.path === file.path;
                return (
                  <button
                    key={file.path}
                    type="button"
                    onClick={() => onSelectPath(file.path)}
                    className={`w-full px-4 py-2.5 text-left transition-colors cursor-pointer ${
                      isSelected ? 'bg-slate-800/80 text-slate-50' : 'text-slate-300 hover:bg-slate-800/40'
                    }`}
                  >
                    <p className="truncate font-mono text-xs font-medium">{file.name}</p>
                    <p className="mt-0.5 truncate text-[11px] text-slate-500">
                      {file.directory} · {file.lineCount} lines
                    </p>
                  </button>
                );
              })}
            </div>
          )}
        </div>

        <div className="rounded-lg border border-slate-800 bg-[#0d121c] lg:col-span-8 flex flex-col overflow-hidden lg:h-[640px]">
          {activeFile ? (
            <>
              <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-800 bg-[#111827] px-4 py-2.5 shrink-0">
                <div className="min-w-0">
                  <p className="truncate font-mono text-xs font-medium text-slate-100">
                    {activeFile.path}
                  </p>
                  <p className="mt-0.5 text-[11px] text-slate-400 tabular-nums">
                    {activeFile.category} · {activeFile.lineCount} lines · {formatByteSize(activeFile.bytes)}
                  </p>
                </div>
                <div className="flex items-center gap-2 shrink-0">
                  <button
                    type="button"
                    onClick={handleCopy}
                    className="inline-flex items-center gap-1.5 rounded-md border border-slate-700 bg-slate-900 px-3 py-1.5 text-xs font-medium text-slate-200 hover:bg-slate-800 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
                  >
                    {copied ? (
                      <>
                        <Check className="h-3.5 w-3.5 text-emerald-400" aria-hidden="true" />
                        Copied
                      </>
                    ) : (
                      <>
                        <Copy className="h-3.5 w-3.5" aria-hidden="true" />
                        Copy
                      </>
                    )}
                  </button>
                  <button
                    type="button"
                    onClick={handleDownload}
                    className="inline-flex items-center gap-1.5 rounded-md border border-slate-700 bg-slate-900 px-3 py-1.5 text-xs font-medium text-slate-200 hover:bg-slate-800 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
                  >
                    <Download className="h-3.5 w-3.5" aria-hidden="true" />
                    Download
                  </button>
                </div>
              </div>

              <div className="flex-1 min-h-0 overflow-auto p-4">
                <pre className="font-mono text-xs leading-5 text-slate-200">
                  <code>
                    {lines.map((line, idx) => (
                      <div key={idx} className="grid grid-cols-[3rem_1fr] gap-4 hover:bg-slate-800/30">
                        <span className="select-none text-right text-slate-600 tabular-nums">
                          {idx + 1}
                        </span>
                        <span className="whitespace-pre">{line.length > 0 ? line : ' '}</span>
                      </div>
                    ))}
                  </code>
                </pre>
              </div>
            </>
          ) : null}
        </div>
      </div>
    </div>
  );
}
