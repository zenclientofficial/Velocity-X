import { collisionMatrix, unityPackages, urpProfiles } from '../data/repoFiles';
import { isCollisionIgnored } from '../utils/projectParsers';

export function ArchitectureView() {
  return (
    <div className="space-y-8">
      <div className="border-b border-slate-800 pb-5">
        <h1 className="text-xl font-semibold text-slate-50">Architecture & Android Specs</h1>
        <p className="mt-1 text-xs text-slate-400">
          Parsed directly from the Stage 0 URP profile JSON specs, GameConstants.cs physics matrix, and
          Packages/manifest.json.
        </p>
      </div>

      <section className="space-y-3">
        <h2 className="text-sm font-semibold text-slate-100">URP 17 Mobile Quality Tiers</h2>
        <div className="rounded-lg border border-slate-800 bg-[#111827] overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-slate-800 bg-slate-900/60 text-slate-400">
              <tr>
                <th className="py-2.5 pl-4 pr-3 font-medium">Setting</th>
                {urpProfiles.map((p) => (
                  <th key={p.profileName} className="py-2.5 px-4 font-medium">
                    <div className="text-slate-100">{p.profileName.replace('URP_Mobile_', '')}</div>
                    <div className="font-normal text-[11px] text-slate-400">{p.targetTier}</div>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/70 tabular-nums">
              <tr>
                <td className="py-2.5 pl-4 pr-3 text-slate-400">Render scale / Upscaler</td>
                {urpProfiles.map((p) => (
                  <td key={p.profileName} className="py-2.5 px-4 font-mono text-slate-200">
                    {p.rendering.renderScale.toFixed(2)}× · {p.rendering.upscalingFilter}
                  </td>
                ))}
              </tr>
              <tr>
                <td className="py-2.5 pl-4 pr-3 text-slate-400">MSAA / HDR</td>
                {urpProfiles.map((p) => (
                  <td key={p.profileName} className="py-2.5 px-4 font-mono text-slate-200">
                    {p.rendering.msaaSampleCount}× · HDR {p.rendering.hdr ? 'On' : 'Off'}
                  </td>
                ))}
              </tr>
              <tr>
                <td className="py-2.5 pl-4 pr-3 text-slate-400">Main shadow map / Distance</td>
                {urpProfiles.map((p) => (
                  <td key={p.profileName} className="py-2.5 px-4 font-mono text-slate-200">
                    {p.shadows.mainLightShadowResolution}px · {p.shadows.shadowDistance}m · {p.shadows.shadowCascades}C
                  </td>
                ))}
              </tr>
              <tr>
                <td className="py-2.5 pl-4 pr-3 text-slate-400">Additional lights / object</td>
                {urpProfiles.map((p) => (
                  <td key={p.profileName} className="py-2.5 px-4 font-mono text-slate-200">
                    {p.lighting.maxAdditionalLightsPerObject} ({p.lighting.additionalLightsRenderingMode})
                  </td>
                ))}
              </tr>
              <tr>
                <td className="py-2.5 pl-4 pr-3 text-slate-400">ASTC albedo / normal</td>
                {urpProfiles.map((p) => (
                  <td key={p.profileName} className="py-2.5 px-4 font-mono text-slate-200">
                    {p.textures.androidCompression} / {p.textures.normalMapCompression}
                  </td>
                ))}
              </tr>
              <tr>
                <td className="py-2.5 pl-4 pr-3 text-slate-400">Mipmap budget / SRP Batcher</td>
                {urpProfiles.map((p) => (
                  <td key={p.profileName} className="py-2.5 px-4 font-mono text-slate-200">
                    {p.textures.mipMapMemoryBudgetMB} MB · {p.rendering.srpBatcher ? 'Enabled' : 'Off'}
                  </td>
                ))}
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section className="space-y-3">
        <div className="flex flex-wrap items-baseline justify-between gap-2">
          <h2 className="text-sm font-semibold text-slate-100">Physics Layer Collision Matrix</h2>
          <p className="text-xs text-slate-400">
            Active contact = C · Ignored = — (derived from GameConstants.IgnoredCollisionPairs)
          </p>
        </div>
        <div className="rounded-lg border border-slate-800 bg-[#111827] overflow-x-auto">
          <table className="w-full text-center text-[11px] font-mono tabular-nums">
            <thead className="border-b border-slate-800 bg-slate-900/60 text-slate-400">
              <tr>
                <th className="py-2.5 pl-4 pr-3 text-left font-sans text-xs font-medium sticky left-0 bg-slate-900/95">
                  Layer
                </th>
                {collisionMatrix.layers.map((col) => (
                  <th key={col.index} className="px-2 py-2.5 font-medium" title={col.name}>
                    L{col.index}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-800/60">
              {collisionMatrix.layers.map((row) => (
                <tr key={row.index} className="hover:bg-slate-800/30">
                  <td className="py-2 pl-4 pr-3 text-left font-sans text-xs text-slate-200 whitespace-nowrap sticky left-0 bg-[#111827]">
                    <span className="mr-2 font-mono text-slate-500">{row.index}</span>
                    {row.name}
                  </td>
                  {collisionMatrix.layers.map((col) => {
                    const ignored = isCollisionIgnored(collisionMatrix, row.name, col.name);
                    return (
                      <td
                        key={col.index}
                        className={`px-2 py-2 ${ignored ? 'text-slate-600' : 'text-amber-400 font-semibold'}`}
                        title={`${row.name} × ${col.name}: ${ignored ? 'Ignored' : 'Collides'}`}
                      >
                        {ignored ? '—' : 'C'}
                      </td>
                    );
                  })}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section className="space-y-3">
        <h2 className="text-sm font-semibold text-slate-100">Pinned Unity Packages</h2>
        <div className="grid grid-cols-1 gap-px rounded-lg border border-slate-800 bg-slate-800 sm:grid-cols-2 lg:grid-cols-3 overflow-hidden">
          {unityPackages.map((pkg) => (
            <div key={pkg.id} className="flex items-center justify-between gap-3 bg-[#111827] px-4 py-2.5">
              <span className="truncate font-mono text-xs text-slate-200">{pkg.id}</span>
              <span className="font-mono text-xs text-slate-400 tabular-nums shrink-0">{pkg.version}</span>
            </div>
          ))}
        </div>
      </section>
    </div>
  );
}
