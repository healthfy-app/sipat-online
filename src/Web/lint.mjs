/**
 * What the type checker does not see, the same for the portal, the player and the site. No style rules: the code follows its own.
 * It imports nothing, so that each app checks itself with the ESLint of its own packages.
 */

/** The rules of React's hooks. A warning also stops the build: see `--max-warnings 0` in each `lint`. */
const hooks = {
  'react-hooks/rules-of-hooks': 'error',
  'react-hooks/exhaustive-deps': 'warn',
};

/** How much one function holds, so that whoever reads it does not have to keep the whole screen in mind. */
const oneFunction = {
  complexity: ['error', 20],
  'max-lines-per-function': ['error', { max: 150, skipBlankLines: true, skipComments: true, IIFEs: true }],
  'max-depth': ['error', 4],
  'max-params': ['error', 5],
};

/** Tests and samples tell a story from top to bottom, and are as long as it is. */
const notProduct = ['**/*.test.{ts,tsx}', '**/test/**', 'playground/**'];

/** The configuration of one app, given the parser and the plugin it has installed. */
export const appLint = (parser, reactHooks) => [
  { ignores: ['dist/', 'node_modules/', 'coverage/', '**/*.d.ts'] },
  { files: ['**/*.{ts,tsx}'], languageOptions: { parser }, plugins: { 'react-hooks': reactHooks }, rules: hooks },
  { files: ['**/*.{ts,tsx}'], ignores: notProduct, rules: oneFunction },
];
