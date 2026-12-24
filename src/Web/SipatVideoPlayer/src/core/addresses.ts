/** Every address outside the site that the player asks for or leads to, in one place. */

export const youTube = {
  /** Without cookies before the person plays it. */
  embed: (id: string) => `https://www.youtube-nocookie.com/embed/${id}`,
  watch: (id: string) => `https://youtu.be/${id}`,
  playerApi: 'https://www.youtube.com/iframe_api',
};

export const vimeo = {
  embed: (id: string) => `https://player.vimeo.com/video/${id}?dnt=1`,
  watch: (id: string) => `https://vimeo.com/${id}`,
  playerApi: 'https://player.vimeo.com/api/player.js',
};

/** The government's avatar of signs (VLibras) and its dictionary. */
export const vLibras = {
  origin: 'https://vlibras.gov.br',
  page: 'https://vlibras.gov.br/app/unity/index.html',
  /** The signs, asked where the files are: the address the dictionary names only redirects there, one trip more for every sign. */
  signs: 'https://dicionario2.vlibras.gov.br/static/BUNDLES/2018.3.1/WEBGL/BR/',
  /** The names of every sign the dictionary has: it publishes the list, about 24 thousand names. */
  names: 'https://dicionario2.vlibras.gov.br/bundles',
};
