/**
 * Every address outside this site that a screen shows or leads to, in one place. Those of the API stay in api/, beside
 * the call that uses each.
 */

/** Where a company's people sign in: its key under the domain of the operation portal (ops.exemplo.com.br -> damare.exemplo.com.br). */
export const companyHost = (key: string, host = window.location.host): string => `${key}.${host.replace(/^ops\./, '')}`;

/** The same, as a link. */
export const companyAddress = (key: string, host = window.location.host): string => `https://${companyHost(key, host)}`;

/** The picture YouTube keeps of its own videos: "mq" for a small tile, "hq" for a card. */
export const youTubePicture = (externalId: string, size: 'mq' | 'hq' = 'hq'): string => `https://i.ytimg.com/vi/${externalId}/${size}default.jpg`;

/** What the link of a video looks like, for who is about to paste one. */
export const videoLinkExample = { YouTube: 'https://www.youtube.com/watch?v=…', Vimeo: 'https://vimeo.com/…' };

/** The sales conversation (the same of sipatonline.com.br/plans.html), already with what to say. */
export const salesConversation = (text: string): string => `https://api.whatsapp.com/send?phone=5511932264036&text=${encodeURIComponent(text)}`;
