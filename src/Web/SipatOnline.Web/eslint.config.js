import reactHooks from 'eslint-plugin-react-hooks';
import tseslint from 'typescript-eslint';
import { appLint } from '../lint.mjs';

const buddy = 'src/learning/buddy';
/** The inside of the character (src/learning/buddy/README.md): each folder only uses the ones before it. */
const inside = ['pieces', 'body', 'studio', 'stage'];
const without = (group, message) => ({ 'no-restricted-imports': ['error', { patterns: [{ group, message }] }] });
const character = [
  { files: [`${buddy}/*.ts`, `${buddy}/traits/*.ts`], ignores: ['**/*.test.ts'],
    rules: without(['three', 'three/*', 'react', 'react-dom', ...inside.map(folder => `./${folder}/*`), ...inside.map(folder => `../${folder}/*`)], 'What a character is knows nothing of how it is drawn, brought or shown.') },
  ...inside.slice(0, -1).map((folder, at) => ({ files: [`${buddy}/${folder}/*.ts`], ignores: ['**/*.test.ts'],
    rules: without(inside.slice(at + 1).map(later => `../${later}/*`), 'Each folder of the character only uses the ones before it.') })),
  { files: ['src/**/*.{ts,tsx}'], ignores: [`${buddy}/**`], rules: without(inside.map(folder => `@/learning/buddy/${folder}/*`), 'This is the inside of the character: use what is in learning/buddy itself.') },
];

/**
 * The pages of the trainings, and the comments under their videos, reach the server only by their door (src/learning/door):
 * whoever opens them decides there what they show and what becomes of what is done in them. The photo is the person's own.
 */
const trainingPages = {
  files: ['src/learning/**/*.{ts,tsx}', 'src/comments/*.{ts,tsx}'],
  ignores: ['src/learning/door/**', `${buddy}/**`, 'src/learning/myPhotoKept.ts', '**/*.test.{ts,tsx}'],
  rules: { 'no-restricted-syntax': ['error', {
    selector: "ImportDeclaration[source.value=/^@.api/][importKind!='type'] > ImportSpecifier[importKind!='type'][imported.name!='ApiError']",
    message: 'The pages of the trainings ask the server through useLearnerDoor.',
  }] },
};

export default [...appLint(tseslint.parser, reactHooks), ...character, trainingPages];
