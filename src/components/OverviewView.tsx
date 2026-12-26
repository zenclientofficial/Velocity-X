import { ArrowRight, Check, Copy, FileCode2, FolderTree } from 'lucide-react';
import { useState } from 'react';
import {
  NEXT_STAGE_COMMAND,
  collisionMatrix,
  repoFiles,
  todoTasks,
  unityPackages,
  unityVersion,
} from '../data/repoFiles';
import { computeTaskMetrics, formatByteSize } from '../utils/projectParsers';

interface OverviewViewProps {
  onOpenFile: (path: string) => void;
  onNavigate: (tab: 'overview' | 'explorer' | 'todo' | 'architecture' | 'docs') => void;
}

const KEY_FILES = [
  { path: 'Assets/_Project/Scripts/Core/GameConstants.cs', role: 'Layers, tags, chunk grid, physics rules' },
  { path: 'Assets/_Project/Editor/ProjectBootstrapValidator.cs', role: 'Idempotent Android, URP, and matrix setup' },
  { path: 'Assets/_Project/Editor/SceneSetupUtility.cs', role: '6-scene skeleton & Build Settings order' },
  { path: 'Assets/_Project/Editor/AndroidBuildAutomation.cs', role: 'ARM64 IL2CPP dev APK / release AAB builder' },
  { path: 'Assets/_Project/Scripts/Core/FrameBudgetMonitor.cs', role: 'Zero-GC Android frame-time monitor' },
  { path: 'Assets/_Project/Tests/EditMode/Stage0BootstrapTests.cs', role: 'NUnit EditMode verification suite' },
  { path: 'Packages/manifest.json', role: 'Unity 6 LTS & URP 17 package dependencies' },
];

export function OverviewView({ onOpenFile, onNavigate }: OverviewViewProps) {
  const [copiedCmd, setCopiedCmd] = useState(false);
  const metrics = computeTaskMetrics(todoTasks);
  const stage0 = metrics.stages[0];
  const totalBytes = repoFiles.reduce((sum, f) => sum + f.bytes, 0);
  const csharpFiles = repoFiles.filter((f) => f.extension === 'cs').length;

  const copyCommand = async () => {
    try {
      await navigator.clipboard.writeText(NEXT_STAGE_COMMAND);
      setCopiedCmd(true);
      window.setTimeout(() => setCopiedCmd(false), 1800);
    } catch {
      setCopiedCmd(false);
    }
  };

  return (
    <div className="space-y-8">
      <section className="flex flex-col gap-4 border-b border-slate-800 pb-6 lg:flex-row lg:items-end lg:justify-between">
        <div className="max-w-2xl space-y-2">
          <p className="text-xs font-medium text-amber-400">Stage 0 Bootstrap Complete</p>
          <h1 className="text-2xl font-semibold tracking-tight text-slate-50 sm:text-3xl [text-wrap:balance]">
            Unity 6 LTS foundation for Android open-world racing
          </h1>
          <p className="text-sm leading-relaxed text-slate-400">
            This repository console inspects the real C# source files, Editor automation scripts, URP mobile
            profiles, and documentation generated in the project root. No WebGL placeholder or HTML5 game demo is
            bundled here.
          </p>
        </div>
        <div className="flex items-center gap-3 text-xs text-slate-400 shrink-0 tabular-nums">
          <span>Unity {unityVersion}</span>
          <span aria-hidden="true">·</span>
          <span>URP 17.0.3</span>
          <span aria-hidden="true">·</span>
          <span>ARM64 / IL2CPP</span>
        </div>
      </section>

      <section className="grid grid-cols-2 gap-4 lg:grid-cols-4">
        <div className="rounded-lg border border-slate-800 bg-[#111827] p-4">
          <p className="text-xs text-slate-400">Stage 0 progress</p>
          <p className="mt-2 font-mono text-2xl font-semibold text-slate-50 tabular-nums">
            {stage0 ? `${stage0.done}/${stage0.total}` : '0/0'}
          </p>
          <p className="mt-1 text-xs text-slate-400 tabular-nums">
            {stage0 ? `${stage0.pending} local Unity step pending` : 'Tasks parsed from TODO.md'}
          </p>
        </div>

        <div className="rounded-lg border border-slate-800 bg-[#111827] p-4">
          <p className="text-xs text-slate-400">Indexed project files</p>
          <p className="mt-2 font-mono text-2xl font-semibold text-slate-50 tabular-nums">
            {repoFiles.length}
          </p>
          <p className="mt-1 text-xs text-slate-400 tabular-nums">
            {csharpFiles} C# files · {formatByteSize(totalBytes)}
          </p>
        </div>

        <div className="rounded-lg border border-slate-800 bg-[#111827] p-4">
          <p className="text-xs text-slate-400">Physics layers</p>
          <p className="mt-2 font-mono text-2xl font-semibold text-slate-50 tabular-nums">
            {collisionMatrix.layers.length}
          </p>
          <p className="mt-1 text-xs text-slate-400 tabular-nums">
            {collisionMatrix.ignoredPairs.length} ignored collision pairs
          </p>
        </div>

        <div className="rounded-lg border border-slate-800 bg-[#111827] p-4">
          <p className="text-xs text-slate-400">Unity packages</p>
          <p className="mt-2 font-mono text-2xl font-semibold text-slate-50 tabular-nums">
            {unityPackages.length}
          </p>
          <p className="mt-1 text-xs text-slate-400">Pinned in Packages/manifest.json</p>
        </div>
      </section>

      <section className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        <div className="rounded-lg border border-slate-800 bg-[#111827] lg:col-span-2">
          <div className="flex items-center justify-between border-b border-slate-800 px-5 py-3.5">
            <h2 className="text-sm font-semibold text-slate-100">Core Stage 0 Deliverables</h2>
            <button
              type="button"
              onClick={() => onNavigate('explorer')}
              className="inline-flex items-center gap-1.5 text-xs font-medium text-amber-400 hover:text-amber-300 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              <FolderTree className="h-3.5 w-3.5" aria-hidden="true" />
              Browse all files
            </button>
          </div>
          <div className="divide-y divide-slate-800/80">
            {KEY_FILES.map((item) => {
              const file = repoFiles.find((f) => f.path === item.path);
              return (
                <button
                  key={item.path}
                  type="button"
                  onClick={() => onOpenFile(item.path)}
                  className="flex w-full items-center justify-between gap-4 px-5 py-3 text-left hover:bg-slate-800/50 transition-colors cursor-pointer"
                >
                  <div className="min-w-0">
                    <div className="flex items-center gap-2">
                      <FileCode2 className="h-3.5 w-3.5 text-slate-400 shrink-0" aria-hidden="true" />
                      <span className="truncate font-mono text-xs font-medium text-slate-100">
                        {item.path}
                      </span>
                    </div>
                    <p className="mt-0.5 pl-5.5 text-xs text-slate-400">{item.role}</p>
                  </div>
                  <span className="font-mono text-xs text-slate-500 tabular-nums shrink-0">
                    {file ? `${file.lineCount} lines` : '—'}
                  </span>
                </button>
              );
            })}
          </div>
        </div>

        <div className="flex flex-col gap-6">
          <div className="rounded-lg border border-slate-800 bg-[#111827] p-5">
            <h2 className="text-sm font-semibold text-slate-100">Stage Roadmap</h2>
            <div className="mt-4 space-y-3.5">
              {metrics.stages.map((s) => (
                <div key={s.stage} className="space-y-1.5">
                  <div className="flex items-center justify-between gap-2 text-xs">
                    <span className="truncate font-medium text-slate-200">{s.stage}</span>
                    <span className="font-mono text-slate-400 tabular-nums shrink-0">
                      {s.done}/{s.total}
                    </span>
                  </div>
                  <div className="h-1.5 w-full overflow-hidden rounded-full bg-slate-800">
                    <div
                      className="h-full rounded-full bg-amber-500 transition-all duration-300"
                      style={{ width: `${s.percent}%` }}
                    />
                  </div>
                </div>
              ))}
            </div>
            <button
              type="button"
              onClick={() => onNavigate('todo')}
              className="mt-5 inline-flex items-center gap-1.5 text-xs font-medium text-slate-300 hover:text-slate-100 transition-colors cursor-pointer"
            >
              Open task checklist
              <ArrowRight className="h-3.5 w-3.5" aria-hidden="true" />
            </button>
          </div>

          <div className="rounded-lg border border-slate-800 bg-[#111827] p-5">
            <h2 className="text-sm font-semibold text-slate-100">Next Stage Command</h2>
            <p className="mt-2 font-mono text-xs leading-relaxed text-slate-300">
              {NEXT_STAGE_COMMAND}
            </p>
            <button
              type="button"
              onClick={copyCommand}
              className="mt-4 inline-flex items-center gap-2 rounded-md bg-amber-500 px-3.5 py-2 text-xs font-semibold text-slate-950 hover:bg-amber-400 transition-colors whitespace-nowrap shrink-0 cursor-pointer"
            >
              {copiedCmd ? (
                <>
                  <Check className="h-3.5 w-3.5" aria-hidden="true" />
                  Copied command
                </>
              ) : (
                <>
                  <Copy className="h-3.5 w-3.5" aria-hidden="true" />
                  Copy Stage 1 command
                </>
              )}
            </button>
          </div>
        </div>
      </section>
    </div>
  );
}
