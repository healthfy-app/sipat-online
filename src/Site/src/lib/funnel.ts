import type { PostHog } from 'posthog-js';

/**
 * How far the visitors get, counted by PostHog to show where the purchase is given up: each page, and the steps below,
 * named in Portuguese because they are read as they are in PostHog's funnels. The project's token comes with the build
 * (VITE_POSTHOG_TOKEN, in .env.production); without it nothing is loaded and nothing is sent.
 *
 * The browser only talks to the site's own address: nginx passes /pulso on to PostHog (nginx.conf), so the CSP stays
 * 'self' and blockers that know PostHog's address let the counts through. Nothing stays on the visitor's device, no
 * cookie and no storage: a visit is one person, and whoever comes back another day is counted again. What the visitor
 * typed is never sent, and what shows the company or the administrator is marked ph-no-capture, which PostHog leaves out
 * of a click and of a recorded visit.
 */
export type Step =
  | '$pageview'
  | 'viu_o_preco'
  | 'abriu_a_compra'
  | 'campo_com_erro'
  | 'preencheu_a_empresa'
  | 'preencheu_o_administrador'
  | 'gerou_o_pagamento'
  | 'pediu_a_proposta'
  | 'abriu_o_orcamento'
  | 'baixou_o_orcamento'
  | 'enviou_o_orcamento'
  | 'concluiu_a_compra';

/** What goes with a step: the plan, the people, the way to pay, never what the visitor typed. */
export type Detail = Record<string, string | number | boolean | string[]>;

const token: string | undefined = import.meta.env.VITE_POSTHOG_TOKEN;

let posthog: PostHog | null = null;
/** The steps taken before PostHog arrives, each with its time; null when nothing will be sent. */
let waiting: { step: Step; detail?: Detail; at: Date }[] | null = token ? [] : null;

/** Loads PostHog apart from the page, which shows without waiting for it. Called once, when the app starts. */
export function startFunnel() {
  if (!token) return;
  import('posthog-js').then(({ default: client }) => {
    client.init(token, {
      api_host: '/pulso',
      // the project is in PostHog's US cloud; for the EU one, "us" becomes "eu" in .env.production and in nginx.conf
      ui_host: import.meta.env.VITE_POSTHOG_UI_HOST,
      defaults: '2026-08-30',
      persistence: 'memory',
      // the pages are counted by the app (App.tsx): a page seen before PostHog arrived still comes before its steps
      capture_pageview: false,
      capture_pageleave: true,
    });
    for (const { step, detail, at } of waiting ?? []) client.capture(step, detail, { timestamp: at });
    waiting = null;
    posthog = client;
  }, () => { waiting = null; });
}

/** Counts a step of the visit. Before PostHog arrives the step waits, with its time; without a token it is dropped. */
export function mark(step: Step, detail?: Detail) {
  if (posthog) posthog.capture(step, detail);
  else if (waiting && waiting.length < 100) waiting.push({ step, detail, at: new Date() });
}
