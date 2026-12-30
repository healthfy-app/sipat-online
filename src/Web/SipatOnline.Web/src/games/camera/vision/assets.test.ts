import { createHash } from 'node:crypto';
import { readFileSync, statSync } from 'node:fs';
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import { engine, models } from './assets';

const library = resolve('..', 'node_modules', '@mediapipe', 'tasks-vision');
const folder = resolve('src', 'games', 'camera', 'models');
const text = (path: string) => readFileSync(path, 'utf8');
const files = ['face', 'hand'] as const;

describe('the vision of the games', () => {
  it('is the version that sends nothing out: the newer ones report their use to Google', () => {
    expect((JSON.parse(text(resolve('package.json'))) as { dependencies: Record<string, string> }).dependencies['@mediapipe/tasks-vision']).toBe('0.10.35');
    expect((JSON.parse(text(resolve(library, 'package.json'))) as { version: string }).version).toBe('0.10.35');
    const code = text(resolve(library, 'vision_bundle.mjs'));
    expect(code).not.toMatch(/https?:\/\/|wss?:\/\//);
    expect(code).not.toMatch(/sendBeacon|XMLHttpRequest|WebSocket/);
  });

  it('knows the size of what it downloads, for the progress to end at the end', () => {
    expect(statSync(resolve(library, 'wasm', 'vision_wasm_module_internal.wasm')).size).toBe(engine.bytes);
    for (const kind of files) expect(statSync(resolve(folder, `${kind}.task`)).size, kind).toBe(models[kind].bytes);
  });

  it('uses the models written down in models/README.md, byte for byte', () => {
    const written = text(resolve(folder, 'README.md'));
    for (const kind of files) expect(written, kind).toContain(createHash('sha256').update(readFileSync(resolve(folder, `${kind}.task`))).digest('hex'));
  });
});
