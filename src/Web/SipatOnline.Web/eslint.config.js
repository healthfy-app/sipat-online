import reactHooks from 'eslint-plugin-react-hooks';
import tseslint from 'typescript-eslint';
import { appLint } from '../lint.mjs';

export default appLint(tseslint.parser, reactHooks);
