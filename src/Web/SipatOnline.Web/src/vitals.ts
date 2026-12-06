import { onCLS, onFCP, onINP, onLCP, onTTFB, type Metric } from 'web-vitals';

/**
 * How fast the pages are on the participants' own devices (real-user measurement): the Core Web Vitals that Google's
 * web-vitals library measures, sent to the API, which keeps them as metrics in the observability dashboard, by page,
 * company and kind of device. Nothing about the person goes: no name, no id, only the page's shape.
 *
 * LCP, FCP and TTFB belong to the page the browser opened (later screens of the app do not reload it); INP and CLS
 * cover the whole visit and are counted under that same page. Everything is sent in one go when the page is hidden or
 * left, the moment the library gives its final values.
 */
export interface VitalReport {
  name: Metric['name'];
  value: number;
}

const endpoint = '/api/client-vitals';
const enabled = import.meta.env.MODE !== 'test';
const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** The page without what identifies a record: /learning/treinamentos/3f2c…/ becomes /learning/treinamentos/{id}. */
export function pageShape(pathname: string): string {
  const parts = pathname.split('/').filter(Boolean).slice(0, 4)
    .map(part => (guid.test(part) || /^\d+$/.test(part) ? '{id}' : part.toLowerCase()));
  return `/${parts.join('/')}`;
}

export function deviceKind(): 'phone' | 'tablet' | 'desktop' {
  const coarse = typeof window.matchMedia === 'function' && window.matchMedia('(pointer: coarse)').matches;
  if (!coarse) return 'desktop';
  return Math.min(window.screen.width, window.screen.height) < 600 ? 'phone' : 'tablet';
}

function connectionKind(): string | null {
  const type = (navigator as Navigator & { connection?: { effectiveType?: unknown } }).connection?.effectiveType;
  return typeof type === 'string' ? type : null;
}

export function installVitalsReporting(): void {
  if (!enabled) return;
  const page = pageShape(window.location.pathname);
  const queue = new Map<string, VitalReport>();
  const keep = (metric: Metric) => { queue.set(metric.name, { name: metric.name, value: metric.value }); };

  const flush = () => {
    if (queue.size === 0) return;
    const body = JSON.stringify({ page, device: deviceKind(), connection: connectionKind(), metrics: [...queue.values()] });
    queue.clear();
    try {
      const sent = typeof navigator.sendBeacon === 'function'
        && navigator.sendBeacon(endpoint, new Blob([body], { type: 'application/json' }));
      if (!sent) void fetch(endpoint, { method: 'POST', keepalive: true, headers: { 'Content-Type': 'application/json' }, body }).catch(() => undefined);
    } catch {
      // measuring must never break the page
    }
  };

  onLCP(keep);
  onFCP(keep);
  onTTFB(keep);
  onINP(keep);
  onCLS(keep);
  addEventListener('visibilitychange', () => { if (document.visibilityState === 'hidden') flush(); });
  addEventListener('pagehide', flush);
}
