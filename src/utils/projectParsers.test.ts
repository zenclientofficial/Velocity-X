import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {
  buildFileEntries,
  classifyRepoFile,
  computeTaskMetrics,
  filterTasks,
  formatByteSize,
  isCollisionIgnored,
  parseGameConstantsLayers,
  parseProjectVersion,
  parseTodoMarkdown,
  parseUnityManifest,
} from './projectParsers';

test('parseTodoMarkdown extracts stages, done flags, priorities, and text', () => {
  const sample = `# Tasks
## Stage 0: Bootstrap
- [x] \`P0\` Create Unity manifest
- [ ] \`P1\` Run local validation
## Stage 1: Vehicle
- [ ] \`P0\` Add WheelCollider controller
`;
  const tasks = parseTodoMarkdown(sample);
  assert.equal(tasks.length, 3);
  assert.equal(tasks[0].stage, 'Stage 0: Bootstrap');
  assert.equal(tasks[0].done, true);
  assert.equal(tasks[0].priority, 'P0');
  assert.equal(tasks[0].text, 'Create Unity manifest');
  assert.equal(tasks[1].done, false);
  assert.equal(tasks[1].priority, 'P1');
  assert.equal(tasks[2].stage, 'Stage 1: Vehicle');

  const metrics = computeTaskMetrics(tasks);
  assert.equal(metrics.total, 3);
  assert.equal(metrics.done, 1);
  assert.equal(metrics.pending, 2);
  assert.equal(metrics.p0Pending, 1);
  assert.equal(metrics.stages[0].percent, 50);
});

test('filterTasks narrows by priority, status, stage, and search text', () => {
  const tasks = parseTodoMarkdown(`
## Stage 0: Bootstrap
- [x] \`P0\` Create manifest
- [ ] \`P1\` Write tests
## Stage 1: Car
- [ ] \`P0\` Build WheelCollider
`);
  assert.equal(
    filterTasks(tasks, { priority: 'P0', status: 'PENDING', query: '', stage: 'ALL' }).length,
    1,
  );
  assert.equal(
    filterTasks(tasks, { priority: 'ALL', status: 'ALL', query: 'wheel', stage: 'ALL' }).length,
    1,
  );
  assert.equal(
    filterTasks(tasks, { priority: 'ALL', status: 'DONE', query: '', stage: 'Stage 0: Bootstrap' }).length,
    1,
  );
});

test('real repo TODO.md, manifest.json, ProjectVersion.txt, and GameConstants.cs parse cleanly', () => {
  const todoRaw = fs.readFileSync('TODO.md', 'utf8');
  const todoTasks = parseTodoMarkdown(todoRaw);
  assert.ok(todoTasks.length >= 25, 'Expected full Stage 0–5 task list in TODO.md');

  const manifestRaw = fs.readFileSync('Packages/manifest.json', 'utf8');
  const pkgs = parseUnityManifest(manifestRaw);
  assert.ok(pkgs.some((p) => p.id === 'com.unity.render-pipelines.universal'));
  assert.ok(pkgs.some((p) => p.id === 'com.unity.inputsystem'));

  const versionRaw = fs.readFileSync('ProjectSettings/ProjectVersion.txt', 'utf8');
  assert.equal(parseProjectVersion(versionRaw), '6000.0.28f1');

  const constantsRaw = fs.readFileSync('Assets/_Project/Scripts/Core/GameConstants.cs', 'utf8');
  const matrix = parseGameConstantsLayers(constantsRaw);
  assert.equal(matrix.layers.length, 12);
  assert.equal(isCollisionIgnored(matrix, 'Checkpoint', 'Road'), true);
  assert.equal(isCollisionIgnored(matrix, 'PlayerVehicle', 'Barrier'), false);
});

test('buildFileEntries classifies Unity paths and formats byte sizes', () => {
  const entries = buildFileEntries({
    '/Assets/_Project/Editor/Foo.cs': 'class Foo {}\n',
    '/Assets/_Project/Tests/EditMode/Bar.cs': 'class Bar {}',
    '/Packages/manifest.json': '{}',
  });
  assert.equal(entries[0].category, 'C# Editor');
  assert.equal(entries[1].category, 'C# Tests');
  assert.equal(entries[2].category, 'Unity Config');
  assert.equal(classifyRepoFile('Assets/_Project/Scripts/Core/X.cs'), 'C# Runtime');
  assert.equal(formatByteSize(512), '512 B');
  assert.equal(formatByteSize(2048), '2.0 KB');
});
