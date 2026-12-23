import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { act, cleanup, fireEvent, render, waitFor } from '@testing-library/react';
import SignLanguageBox from '../../src/react/SignLanguageBox';
import { texts } from '../../src/react/texts';
import type { Signing } from '../../src/react/useSigning';

vi.mock('../../src/react/avatarHome', () => ({
  findAvatar: () => Promise.resolve({ origin: window.location.origin, page: '/libras/avatar/index.html', own: true }),
  findSigns: () => Promise.resolve('/libras/sinais/'),
  signNames: () => Promise.resolve(null),
  fetchSign: () => Promise.resolve(),
  signShelf: 'libras-sinais-v1',
}));

// what the signing says to the box (the video is stopped for the avatar, this browser can stop it), and what the box asked of it
const signing = vi.hoisted(() => ({ waiting: false, canWait: true, asked: null as Signing | null }));
vi.mock('../../src/react/useSigning', () => ({
  useSigning: (_frame: unknown, _video: unknown, asked: Signing) => {
    signing.asked = asked;
    return { waiting: signing.waiting, canWait: signing.canWait };
  },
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
  const videoRef = { current: document.createElement('video') };
  const onClose = () => undefined;
  const box = () => <SignLanguageBox onClose={onClose} src="/libras.vtt" videoRef={videoRef} />;
  // all of it inside act: the box is done listening to the avatar before anything is heard from it, on a slow machine too
  let view!: ReturnType<typeof render>;
  await act(async () => { view = render(box()); });
  /** The signing has something new to say to the box. */
  const told = (now: Partial<typeof signing>) => act(() => { Object.assign(signing, now); view.rerender(box()); });
  if (!canDraw) return { ...view, told, frame: null as unknown as HTMLIFrameElement };
  const frame = await waitFor(() => {
    const found = view.container.querySelector('iframe');
    if (!found) throw new Error('no avatar yet');
    return found;
  });
  Object.assign(frame.contentWindow!, { WebGLRenderingContext: Engine });
  fireEvent.load(frame);
  return { ...view, told, frame };
}
const says = (frame: HTMLIFrameElement, event: string, data?: unknown) => act(() => {
  window.dispatchEvent(new MessageEvent('message', { data: { type: 'unity_event', event, data }, source: frame.contentWindow }));
});
/** The engine draws one picture, and the page gets its turn before the browser shows it. */
const draws = () => act(async () => { new Engine().clearColor(); await Promise.resolve(); });
const shown = (container: HTMLElement) => container.querySelector('.sipat-player-libras')!.classList.contains('is-drawn');

describe('the avatar coming into the picture', () => {
  beforeEach(() => {
    Object.assign(signing, { waiting: false, canWait: true, asked: null });
    window.localStorage.clear();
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

describe('the video waiting for the avatar, in the box', () => {
  beforeEach(() => {
    Object.assign(signing, { waiting: false, canWait: true, asked: null });
    window.localStorage.clear();
    Engine.sheet = 3;
    Engine.target = null;
    vi.stubGlobal('fetch', vi.fn(() => Promise.resolve(new Response('WEBVTT\n\n00:00:01.000 --> 00:00:03.000\nUSAR CAPACETE\n'))));
  });
  afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.restoreAllMocks(); Engine.prototype.clearColor = itsOwn; });
  const waitButton = (container: HTMLElement) => container.querySelector<HTMLButtonElement>(`button[aria-label="${texts.signLanguageWait}"]`);
  const noWait = (container: HTMLElement) => [...container.querySelectorAll('button')].find(button => button.textContent === texts.signLanguageNoWait);

  it('waits unless the participant said not to, and keeps the choice', async () => {
    const { container, unmount } = await open();
    expect(signing.asked?.waits).toBe(true);
    expect(waitButton(container)?.getAttribute('aria-pressed')).toBe('true');
    fireEvent.click(waitButton(container)!);
    expect(signing.asked?.waits).toBe(false);
    expect(waitButton(container)?.getAttribute('aria-pressed')).toBe('false');
    unmount();
    const again = await open();
    expect(signing.asked?.waits).toBe(false);
    fireEvent.click(waitButton(again.container)!);
    expect(signing.asked?.waits).toBe(true);
  });

  it('says why the video stopped, the first times only, and offers not to wait', async () => {
    const { container, frame, told } = await open();
    await says(frame, 'on_load_player');
    await draws();
    const clock = vi.spyOn(Date, 'now');
    let time = 1_000_000;
    clock.mockImplementation(() => time);
    // a stop too short to read the note in is not one of the times it was said
    await told({ waiting: true });
    time += 400;
    await told({ waiting: false });
    for (let stop = 1; stop <= 4; stop++) {
      await told({ waiting: true });
      expect(container.textContent?.includes(texts.signLanguageWaiting), `stop ${stop}`).toBe(stop <= 3);
      time += 2000;
      await told({ waiting: false });
      expect(container.textContent).not.toContain(texts.signLanguageWaiting);
    }
  });

  it('stops waiting when the participant says so in the note', async () => {
    const { container, frame, told } = await open();
    await says(frame, 'on_load_player');
    await draws();
    await told({ waiting: true });
    fireEvent.click(noWait(container)!);
    expect(signing.asked?.waits).toBe(false);
    expect(window.localStorage.getItem('sipat-player-libras-wait')).toBe('off');
  });

  it('offers not to wait while the video is stopped for an avatar still coming', async () => {
    const { container, told } = await open();
    expect(signing.asked?.coming).toBe(true);
    expect(noWait(container)).toBeUndefined();
    await told({ waiting: true });
    expect(container.textContent).toContain(texts.signLanguageLoading);
    fireEvent.click(noWait(container)!);
    expect(signing.asked?.waits).toBe(false);
  });

  it('offers no waiting where the browser cannot stop the video', async () => {
    signing.canWait = false;
    const { container } = await open();
    expect(waitButton(container)).toBeNull();
  });

  it('makes no video wait for an avatar that this device cannot draw', async () => {
    await open(false);
    expect(signing.asked?.coming).toBe(false);
    expect(signing.asked?.ready).toBe(false);
  });
});
