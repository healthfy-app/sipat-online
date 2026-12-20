import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, waitFor } from '@testing-library/react';
import SignLanguageBox from '../../src/react/SignLanguageBox';
import { texts } from '../../src/react/texts';

vi.mock('../../src/react/avatarHome', () => ({
  findAvatar: () => Promise.resolve({ origin: window.location.origin, page: '/libras/avatar/index.html', own: true }),
  findSigns: () => Promise.resolve('/libras/sinais/'),
  signNames: () => Promise.resolve(null),
  fetchSign: () => Promise.resolve(),
  signShelf: 'libras-sinais-v1',
}));

/** The avatar's engine as the box sees it: what it draws on, and what a corner of its last picture holds. */
class Engine {
  /** How solid the white sheet is in the corner of the picture (0 clear, 255 solid). */
  static sheet = 255;
  /** Where the engine is drawing: null is the screen. */
  static target: object | null = null;
  FRAMEBUFFER_BINDING = 1;
  RGBA = 2;
  UNSIGNED_BYTE = 3;
  drawingBufferHeight = 300;
  clearColor() { /* the avatar's own */ }
  getParameter() { return Engine.target; }
  readPixels(_x: number, _y: number, _width: number, _height: number, _format: number, _type: number, pixel: Uint8Array) { pixel[3] = Engine.sheet; }
}
const itsOwn = Engine.prototype.clearColor;

/** The box with the avatar's page loaded in it. */
async function open(canDraw = true) {
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(canDraw ? { getExtension: () => null } as unknown as RenderingContext : null);
  const view = render(<SignLanguageBox onClose={() => undefined} src="/libras.vtt" videoRef={{ current: document.createElement('video') }} />);
  if (!canDraw) return { ...view, frame: null as unknown as HTMLIFrameElement };
  const frame = await waitFor(() => {
    const found = view.container.querySelector('iframe');
    if (!found) throw new Error('no avatar yet');
    return found;
  });
  Object.assign(frame.contentWindow!, { WebGLRenderingContext: Engine });
  fireEvent.load(frame);
  return { ...view, frame };
}
const says = (frame: HTMLIFrameElement, event: string, data?: unknown) => act(() => {
  window.dispatchEvent(new MessageEvent('message', { data: { type: 'unity_event', event, data }, source: frame.contentWindow }));
});
/** The engine draws one picture, and the page gets its turn before the browser shows it. */
const draws = () => act(async () => { new Engine().clearColor(); await Promise.resolve(); });
const shown = (container: HTMLElement) => container.querySelector('.sipat-player-libras')!.classList.contains('is-drawn');

describe('the avatar coming into the picture', () => {
  beforeEach(() => {
    Engine.sheet = 255;
    Engine.target = null;
    vi.stubGlobal('fetch', vi.fn(() => Promise.resolve(new Response('WEBVTT\n\n00:00:01.000 --> 00:00:03.000\nUSAR CAPACETE\n'))));
  });
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.restoreAllMocks(); Engine.prototype.clearColor = itsOwn; });

  it('stays unseen while the engine has not said it is up, however clear its picture is', async () => {
    const { container, frame } = await open();
    Engine.sheet = 0;
    await draws();
    expect(shown(container)).toBe(false);
    expect(container.textContent).toContain(texts.signLanguageLoading);
    await says(frame, 'update_progress', 0.9);
    await draws();
    expect(shown(container)).toBe(false);
  });

  it('stays unseen under the white sheet the engine keeps over its first pictures, and shows once the sheet is gone', async () => {
    const { container, frame } = await open();
    await says(frame, 'on_load_player');
    await draws();
    expect(shown(container)).toBe(false);
    Engine.sheet = 120;
    await draws();
    expect(shown(container)).toBe(false);
    Engine.sheet = 3;
    await draws();
    expect(shown(container)).toBe(true);
    expect(container.textContent).not.toContain(texts.signLanguageLoading);
    // and the engine's drawing is left as it was
    expect(Engine.prototype.clearColor).toBe(itsOwn);
  });

  it('does not take for the screen a picture the engine draws somewhere else', async () => {
    const { container, frame } = await open();
    await says(frame, 'on_load_player');
    Engine.sheet = 0;
    Engine.target = {};
    await draws();
    expect(shown(container)).toBe(false);
    Engine.target = null;
    await draws();
    expect(shown(container)).toBe(true);
  });

  it('says so, and loads no avatar, on a device that cannot draw it', async () => {
    const { container } = await open(false);
    expect(container.querySelector('[role="alert"]')?.textContent).toBe(texts.signLanguageUnsupported);
    expect(container.querySelector('iframe')).toBeNull();
  });
});
