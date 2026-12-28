import { readdirSync } from 'fs';
import { results } from './helpers.js';

// Imports every test file and sets the exit code
// Input: none
// Output: none
const runAll = async () => {
  const folder = new URL('.', import.meta.url);
  const files = readdirSync(folder).filter((name) => name.endsWith('.test.js'));

  for (const file of files) {
    try {
      await import(new URL(file, folder));
    } catch (error) {
      results.failed += 1;
      console.error(`FAIL ${file} did not load\n  ${error.stack}`);
    }
  }
  console.log(`${results.passed} passed, ${results.failed} failed`);
  process.exitCode = results.failed > 0 ? 1 : 0;
};

runAll();
