import {
  buildFileEntries,
  parseGameConstantsLayers,
  parseProjectVersion,
  parseTodoMarkdown,
  parseUnityManifest,
  type FileEntry,
  type UrpProfile,
} from '../utils/projectParsers';

const unityAssetsRaw = import.meta.glob(
  [
    '/Packages/manifest.json',
    '/ProjectSettings/ProjectVersion.txt',
    '/Assets/_Project/**/*.cs',
    '/Assets/_Project/**/*.asmdef',
    '/Assets/_Project/**/*.asset',
    '/Assets/_Project/**/*.profile.json',
    '/Assets/_Project/**/*.md',
    '/README.md',
    '/ARCHITECTURE.md',
    '/DEVELOPMENT_LOG.md',
    '/PROJECT_STATUS.md',
    '/TODO.md',
  ],
  { query: '?raw', import: 'default', eager: true },
) as Record<string, string>;

export const repoFiles: FileEntry[] = buildFileEntries(unityAssetsRaw);

export function getRepoFile(path: string): FileEntry | undefined {
  return repoFiles.find((f) => f.path === path);
}

export const todoMarkdown = getRepoFile('TODO.md')?.content ?? '';
export const devLogMarkdown = getRepoFile('DEVELOPMENT_LOG.md')?.content ?? '';
export const statusMarkdown = getRepoFile('PROJECT_STATUS.md')?.content ?? '';
export const architectureMarkdown = getRepoFile('ARCHITECTURE.md')?.content ?? '';
export const readmeMarkdown = getRepoFile('README.md')?.content ?? '';

export const todoTasks = parseTodoMarkdown(todoMarkdown);
export const unityVersion = parseProjectVersion(
  getRepoFile('ProjectSettings/ProjectVersion.txt')?.content ?? '',
);
export const unityPackages = parseUnityManifest(
  getRepoFile('Packages/manifest.json')?.content ?? '',
);
export const collisionMatrix = parseGameConstantsLayers(
  getRepoFile('Assets/_Project/Scripts/Core/GameConstants.cs')?.content ?? '',
);

export const urpProfiles: UrpProfile[] = [
  'Assets/_Project/Settings/URP_Mobile_Low.profile.json',
  'Assets/_Project/Settings/URP_Mobile_Balanced.profile.json',
  'Assets/_Project/Settings/URP_Mobile_High.profile.json',
]
  .map((path) => {
    const raw = getRepoFile(path)?.content;
    if (!raw) return null;
    try {
      return JSON.parse(raw) as UrpProfile;
    } catch {
      return null;
    }
  })
  .filter((p): p is UrpProfile => p !== null);

export const NEXT_STAGE_COMMAND =
  'Proceed to Stage 1: Core Boot & Drivable Car (VehicleConfigSO presets, WheelCollider hybrid physics, assists, nitro, Cinemachine 3 camera, Input System touch/tilt/gamepad, and minimal mobile HUD).';
