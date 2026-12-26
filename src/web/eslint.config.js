import js from '@eslint/js';
import checkFile from 'eslint-plugin-check-file';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

// Naming rules: docs/conventions.md. MUI licence rules: docs/frontend.md.
export default tseslint.config(
  { ignores: ['dist', 'src/api/generated'] },
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.strictTypeChecked,
      tseslint.configs.stylisticTypeChecked,
      reactHooks.configs.flat.recommended,
    ],
    languageOptions: {
      globals: globals.browser,
      parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname },
    },
    plugins: { 'check-file': checkFile },
    rules: {
      // Free MUI only: no Pro/Premium packages and no licence keys.
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            {
              regex: '^@mui/x-([a-z-]+-(pro|premium)|license)(/|$)',
              message: 'Only free (MIT) MUI packages are allowed. See docs/frontend.md.',
            },
          ],
        },
      ],
      '@typescript-eslint/naming-convention': [
        'error',
        { selector: 'default', format: ['camelCase'] },
        { selector: 'import', format: ['camelCase', 'PascalCase'] },
        // TypeScript only accepts an unused parameter when its name starts with an underscore.
        {
          selector: 'parameter',
          modifiers: ['unused'],
          format: ['camelCase'],
          leadingUnderscore: 'allow',
        },
        // PascalCase for components, UPPER_CASE for module-level constants.
        { selector: 'variable', format: ['camelCase', 'PascalCase', 'UPPER_CASE'] },
        { selector: 'function', format: ['camelCase', 'PascalCase'] },
        {
          selector: ['variable', 'parameter', 'typeProperty'],
          types: ['boolean'],
          format: ['PascalCase'],
          prefix: ['is', 'has', 'should', 'can'],
        },
        { selector: 'variable', modifiers: ['destructured'], format: null },
        { selector: 'typeLike', format: ['PascalCase'] },
        {
          selector: 'interface',
          format: ['PascalCase'],
          custom: { regex: '^I[A-Z]', match: false },
        },
        // Object keys follow what they are for (CSS selectors, HTTP headers, library options).
        { selector: ['objectLiteralProperty', 'objectLiteralMethod'], format: null },
      ],
      'check-file/filename-naming-convention': [
        'error',
        { 'src/**/*.tsx': 'PASCAL_CASE', 'src/**/*.ts': 'CAMEL_CASE' },
        { ignoreMiddleExtensions: true },
      ],
    },
  },
  {
    // The entry point keeps Vite's conventional lower-case name.
    files: ['src/main.tsx'],
    rules: { 'check-file/filename-naming-convention': 'off' },
  },
);
