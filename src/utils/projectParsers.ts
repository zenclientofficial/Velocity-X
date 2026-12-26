export type TaskPriority = 'P0' | 'P1' | 'P2' | 'OTHER';

export interface TodoTask {
  id: string;
  stage: string;
  done: boolean;
  priority: TaskPriority;
  text: string;
}

export interface StageSummary {
  stage: string;
  total: number;
  done: number;
  pending: number;
  percent: number;
}

export interface TaskMetrics {
  total: number;
  done: number;
  pending: number;
  p0Pending: number;
  stages: StageSummary[];
}

export interface FileEntry {
  path: string;
  name: string;
  directory: string;
  extension: string;
  content: string;
  lineCount: number;
  bytes: number;
  category: 'C# Runtime' | 'C# Editor' | 'C# Tests' | 'Unity Config' | 'Documentation' | 'Project';
}

export interface UrpProfile {
  profileName: string;
  targetTier: string;
  unityVersion: string;
  urpPackageVersion: string;
  rendererAsset: string;
  rendering: {
    srpBatcher: boolean;
    gpuResidentDrawer: boolean;
    hdr: boolean;
    renderScale: number;
    upscalingFilter: string;
    msaaSampleCount: number;
    opaqueTexture: boolean;
    depthTexture: boolean;
  };
  shadows: {
    mainLightShadows: boolean;
    mainLightShadowResolution: number;
    shadowDistance: number;
    shadowCascades: number;
    softShadows: boolean;
    additionalLightShadows: boolean;
  };
  lighting: {
    mainLightRenderingMode: string;
    additionalLightsRenderingMode: string;
    maxAdditionalLightsPerObject: number;
    mixedLightingSupported: boolean;
    reflectionProbeBlending: boolean;
    reflectionProbeBoxProjection: boolean;
  };
  postProcessing: {
    enabled: boolean;
    gradingMode: string;
    lutSize: number;
    allowBloom: boolean;
    allowVignette: boolean;
    allowColorAdjustments: boolean;
    allowMotionBlur: boolean;
  };
  textures: {
    androidCompression: string;
    normalMapCompression: string;
    uiCompression: string;
    streamingMipmaps: boolean;
    mipMapMemoryBudgetMB: number;
  };
}

export interface LayerDef {
  index: number;
  name: string;
}

export interface CollisionMatrixData {
  layers: LayerDef[];
  ignoredPairs: Array<[string, string]>;
}

export function classifyRepoFile(path: string): FileEntry['category'] {
  if (path.includes('/Tests/')) return 'C# Tests';
  if (path.includes('/Editor/')) return 'C# Editor';
  if (path.endsWith('.cs')) return 'C# Runtime';
  if (path.endsWith('.md')) return 'Documentation';
  if (
    path.endsWith('.asmdef') ||
    path.endsWith('.asset') ||
    path.endsWith('.profile.json') ||
    path.startsWith('Packages/') ||
    path.startsWith('ProjectSettings/')
  ) {
    return 'Unity Config';
  }
  return 'Project';
}

export function buildFileEntries(rawMap: Record<string, string>): FileEntry[] {
  return Object.entries(rawMap)
    .map(([rawPath, content]) => {
      const cleanPath = rawPath.replace(/^\/+/, '');
      const segments = cleanPath.split('/');
      const name = segments[segments.length - 1] ?? cleanPath;
      const directory = segments.length > 1 ? segments.slice(0, -1).join('/') : '/';
      const extMatch = name.match(/\.([^.]+)$/);
      const extension = extMatch ? extMatch[1].toLowerCase() : '';
      const lineCount = content.length === 0 ? 0 : content.split(/\r?\n/).length;
      const bytes = new TextEncoder().encode(content).length;
      return {
        path: cleanPath,
        name,
        directory,
        extension,
        content,
        lineCount,
        bytes,
        category: classifyRepoFile(cleanPath),
      };
    })
    .sort((a, b) => a.path.localeCompare(b.path));
}

export function parseTodoMarkdown(markdown: string): TodoTask[] {
  const lines = markdown.split(/\r?\n/);
  const tasks: TodoTask[] = [];
  let currentStage = 'General';
  let idx = 0;

  for (const rawLine of lines) {
    const line = rawLine.trim();
    const headingMatch = line.match(/^##\s+(.+)$/);
    if (headingMatch) {
      currentStage = headingMatch[1].trim();
      continue;
    }

    const taskMatch = line.match(/^-\s+\[([xX ])\]\s+(.*)$/);
    if (!taskMatch) continue;

    const done = taskMatch[1].toLowerCase() === 'x';
    let remainder = taskMatch[2].trim();
    let priority: TaskPriority = 'OTHER';

    const priorityMatch = remainder.match(/^`?(P[012])`?\s+(.*)$/);
    if (priorityMatch) {
      priority = priorityMatch[1] as TaskPriority;
      remainder = priorityMatch[2].trim();
    }

    tasks.push({
      id: `task-${idx++}`,
      stage: currentStage,
      done,
      priority,
      text: remainder,
    });
  }

  return tasks;
}

export function computeTaskMetrics(tasks: TodoTask[]): TaskMetrics {
  const stageMap = new Map<string, { total: number; done: number }>();
  let done = 0;
  let p0Pending = 0;

  for (const t of tasks) {
    if (t.done) done++;
    else if (t.priority === 'P0') p0Pending++;

    const current = stageMap.get(t.stage) ?? { total: 0, done: 0 };
    current.total++;
    if (t.done) current.done++;
    stageMap.set(t.stage, current);
  }

  const stages: StageSummary[] = Array.from(stageMap.entries()).map(([stage, counts]) => ({
    stage,
    total: counts.total,
    done: counts.done,
    pending: counts.total - counts.done,
    percent: counts.total === 0 ? 0 : Math.round((counts.done / counts.total) * 100),
  }));

  return {
    total: tasks.length,
    done,
    pending: tasks.length - done,
    p0Pending,
    stages,
  };
}

export function filterTasks(
  tasks: TodoTask[],
  options: {
    priority: 'ALL' | TaskPriority;
    status: 'ALL' | 'DONE' | 'PENDING';
    query: string;
    stage: string;
  },
): TodoTask[] {
  const q = options.query.trim().toLowerCase();
  return tasks.filter((t) => {
    if (options.priority !== 'ALL' && t.priority !== options.priority) return false;
    if (options.status === 'DONE' && !t.done) return false;
    if (options.status === 'PENDING' && t.done) return false;
    if (options.stage !== 'ALL' && t.stage !== options.stage) return false;
    if (q && !t.text.toLowerCase().includes(q) && !t.stage.toLowerCase().includes(q)) return false;
    return true;
  });
}

export function parseProjectVersion(raw: string): string {
  const match = raw.match(/m_EditorVersion:\s*([^\r\n]+)/);
  return match ? match[1].trim() : 'Unknown';
}

export function parseUnityManifest(raw: string): Array<{ id: string; version: string }> {
  try {
    const parsed = JSON.parse(raw) as { dependencies?: Record<string, string> };
    const deps = parsed.dependencies ?? {};
    return Object.entries(deps)
      .filter(([id]) => !id.startsWith('com.unity.modules.'))
      .map(([id, version]) => ({ id, version }))
      .sort((a, b) => a.id.localeCompare(b.id));
  } catch {
    return [];
  }
}

export function parseGameConstantsLayers(csSource: string): CollisionMatrixData {
  const layerIndexByConst = new Map<string, LayerDef>();
  const constRe = /public const int (\w+)\s*=\s*(\d+);/g;
  const nameRe = /public const string (\w+)Name\s*=\s*"([^"]+)";/g;
  const namesByKey = new Map<string, string>();

  let nm: RegExpExecArray | null;
  while ((nm = nameRe.exec(csSource)) !== null) {
    namesByKey.set(nm[1], nm[2]);
  }

  let lm: RegExpExecArray | null;
  while ((lm = constRe.exec(csSource)) !== null) {
    const key = lm[1];
    const index = Number.parseInt(lm[2], 10);
    if (index >= 8 && namesByKey.has(key)) {
      layerIndexByConst.set(key, { index, name: namesByKey.get(key)! });
    }
  }

  const layers = Array.from(layerIndexByConst.values()).sort((a, b) => a.index - b.index);
  const pairRe = /\(Layers\.(\w+),\s*Layers\.(\w+)\)/g;
  const ignoredPairs: Array<[string, string]> = [];
  let pm: RegExpExecArray | null;
  while ((pm = pairRe.exec(csSource)) !== null) {
    const a = layerIndexByConst.get(pm[1]);
    const b = layerIndexByConst.get(pm[2]);
    if (a && b) {
      ignoredPairs.push([a.name, b.name]);
    }
  }

  return { layers, ignoredPairs };
}

export function isCollisionIgnored(
  matrix: CollisionMatrixData,
  layerA: string,
  layerB: string,
): boolean {
  return matrix.ignoredPairs.some(
    ([a, b]) => (a === layerA && b === layerB) || (a === layerB && b === layerA),
  );
}

export function formatByteSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
}
