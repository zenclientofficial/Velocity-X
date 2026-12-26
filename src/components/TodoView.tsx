import { CheckCircle2, Circle, Search } from 'lucide-react';
import { useMemo, useState } from 'react';
import { todoTasks } from '../data/repoFiles';
import { computeTaskMetrics, filterTasks, type TaskPriority } from '../utils/projectParsers';

export function TodoView() {
  const [priority, setPriority] = useState<'ALL' | TaskPriority>('ALL');
  const [status, setStatus] = useState<'ALL' | 'DONE' | 'PENDING'>('ALL');
  const [stage, setStage] = useState<string>('ALL');
  const [query, setQuery] = useState('');

  const metrics = useMemo(() => computeTaskMetrics(todoTasks), []);
  const filtered = useMemo(
    () => filterTasks(todoTasks, { priority, status, stage, query }),
    [priority, status, stage, query],
  );

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between border-b border-slate-800 pb-5">
        <div>
          <h1 className="text-xl font-semibold text-slate-50">Task Checklist (TODO.md)</h1>
          <p className="mt-1 text-xs text-slate-400 tabular-nums">
            {metrics.done} completed · {metrics.pending} remaining · {metrics.p0Pending} pending P0 items
          </p>
        </div>

        <div className="relative w-full sm:w-64">
          <Search
            className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-slate-500"
            aria-hidden="true"
          />
          <input
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Search tasks..."
            aria-label="Search checklist tasks"
            className="w-full rounded-md border border-slate-800 bg-[#111827] py-2 pl-9 pr-3 text-xs text-slate-100 placeholder:text-slate-500 focus:border-amber-500 focus:outline-none"
          />
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-3">
        <div className="flex items-center gap-1 rounded-lg border border-slate-800 bg-[#111827] p-1">
          {(['ALL', 'DONE', 'PENDING'] as const).map((st) => (
            <button
              key={st}
              type="button"
              onClick={() => setStatus(st)}
              className={`rounded-md px-3 py-1.5 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                status === st ? 'bg-slate-800 text-slate-50' : 'text-slate-400 hover:text-slate-200'
              }`}
            >
              {st === 'ALL' ? 'All states' : st === 'DONE' ? 'Completed' : 'Pending'}
            </button>
          ))}
        </div>

        <div className="flex items-center gap-1 rounded-lg border border-slate-800 bg-[#111827] p-1">
          {(['ALL', 'P0', 'P1', 'P2'] as const).map((p) => (
            <button
              key={p}
              type="button"
              onClick={() => setPriority(p)}
              className={`rounded-md px-3 py-1.5 text-xs font-medium transition-colors whitespace-nowrap shrink-0 cursor-pointer ${
                priority === p ? 'bg-slate-800 text-slate-50' : 'text-slate-400 hover:text-slate-200'
              }`}
            >
              {p === 'ALL' ? 'All priorities' : p}
            </button>
          ))}
        </div>

        <label className="sr-only" htmlFor="stage-filter">
          Filter by stage
        </label>
        <select
          id="stage-filter"
          value={stage}
          onChange={(e) => setStage(e.target.value)}
          className="rounded-lg border border-slate-800 bg-[#111827] px-3 py-2 text-xs text-slate-200 focus:border-amber-500 focus:outline-none"
        >
          <option value="ALL">All stages</option>
          {metrics.stages.map((s) => (
            <option key={s.stage} value={s.stage}>
              {s.stage}
            </option>
          ))}
        </select>
      </div>

      <div className="rounded-lg border border-slate-800 bg-[#111827] overflow-hidden">
        {filtered.length === 0 ? (
          <div className="p-8 text-center">
            <p className="text-sm text-slate-300">No tasks match the active filters.</p>
            <button
              type="button"
              onClick={() => {
                setPriority('ALL');
                setStatus('ALL');
                setStage('ALL');
                setQuery('');
              }}
              className="mt-3 rounded-md border border-slate-700 px-3 py-1.5 text-xs font-medium text-slate-200 hover:bg-slate-800 transition-colors cursor-pointer"
            >
              Reset filters
            </button>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-slate-800 bg-slate-900/60 text-slate-400">
                <tr>
                  <th className="py-2.5 pl-4 pr-3 font-medium w-24">State</th>
                  <th className="py-2.5 px-3 font-medium w-16">Priority</th>
                  <th className="py-2.5 px-3 font-medium">Task</th>
                  <th className="py-2.5 pl-3 pr-4 font-medium w-52">Stage</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-800/70">
                {filtered.map((task) => (
                  <tr key={task.id} className="hover:bg-slate-800/35">
                    <td className="py-3 pl-4 pr-3 whitespace-nowrap">
                      <span
                        className={`inline-flex items-center gap-1.5 font-medium ${
                          task.done ? 'text-emerald-400' : 'text-slate-400'
                        }`}
                      >
                        {task.done ? (
                          <CheckCircle2 className="h-3.5 w-3.5" aria-hidden="true" />
                        ) : (
                          <Circle className="h-3.5 w-3.5" aria-hidden="true" />
                        )}
                        {task.done ? 'Done' : 'Pending'}
                      </span>
                    </td>
                    <td
                      className={`py-3 px-3 font-mono font-medium tabular-nums ${
                        task.priority === 'P0'
                          ? 'text-amber-400'
                          : task.priority === 'P1'
                            ? 'text-sky-400'
                            : 'text-slate-400'
                      }`}
                    >
                      {task.priority}
                    </td>
                    <td className="py-3 px-3 text-slate-200">{task.text}</td>
                    <td className="py-3 pl-3 pr-4 text-slate-400 whitespace-nowrap">{task.stage}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
