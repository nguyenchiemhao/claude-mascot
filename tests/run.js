import { spawn } from 'child_process';
import { readdirSync } from 'fs';
import { fileURLToPath } from 'url';
import { results } from './helpers.js';

const SELF = fileURLToPath(import.meta.url);

// Runs one test file in this process and sets the exit code
// Input: file (name inside the tests folder)
// Output: none
const runFile = async (file) => {
  try {
    await import(new URL(file, import.meta.url));
  } catch (error) {
    results.failed += 1;
    console.error(`FAIL ${file} did not load\n  ${error.stack}`);
  }
  console.log(`${file}: ${results.passed} passed, ${results.failed} failed`);
  process.exitCode = results.failed > 0 ? 1 : 0;
};

// Runs every test file at the same time, each in its own process
// Input: none
// Output: none
const runAll = () => {
  const folder = new URL('.', import.meta.url);

  readdirSync(folder)
    .filter((name) => name.endsWith('.test.js'))
    .forEach((file) => {
      spawn(process.execPath, [SELF, file], { stdio: 'inherit' }).on(
        'exit',
        (code) => {
          if (code !== 0) process.exitCode = 1;
        }
      );
    });
};

if (process.argv[2]) runFile(process.argv[2]);
else runAll();
