import assert from 'assert';
import { readFileSync } from 'fs';
import { WATER_PERIOD } from '../src/view/water.js';
import { test } from './helpers.js';

const read = (path) =>
  readFileSync(new URL(`../src/view/${path}`, import.meta.url), 'utf8');

test('every water motion repeats exactly when shader time restarts', () => {
  const source = read('water.js') + read('environment.js');
  const speeds = [...source.matchAll(/uTime \* ([\d.]+)( \* \(1\.0 - 3\.5)?/g)];
  const cycles = speeds.flatMap(([, speed, isCaustic]) =>
    (isCaustic ? [1, 2, 3, 4].map((n) => 1 - 3.5 / n) : [1]).map(
      (factor) => (Number(speed) * factor * WATER_PERIOD) / (2 * Math.PI)
    )
  );

  assert.strictEqual(cycles.length, 9);
  for (const cycle of cycles) {
    assert.ok(Math.abs(cycle - Math.round(cycle)) < 1e-6, `${cycle}`);
  }
});
