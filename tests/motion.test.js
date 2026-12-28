import assert from 'assert';
import { dropFood, stepFood } from '../src/sim/food.js';
import { nightLevel, stepMotion } from '../src/sim/motion.js';
import { SPECIES, TANK } from '../src/sim/species.js';
import { between, createTank } from '../src/sim/tank.js';
import { seededRandom, test } from './helpers.js';

const STEP = 1 / 30;

const speedOf = ({ velocity: v }) => Math.hypot(v.x, v.y, v.z);

// Gives the mean distance between every two fish
// Input: fish array
// Output: number
const meanDistance = (fish) => {
  let sum = 0;
  let pairs = 0;

  fish.forEach((a, i) =>
    fish.slice(i + 1).forEach((b) => {
      sum += Math.hypot(
        a.position.x - b.position.x,
        a.position.y - b.position.y,
        a.position.z - b.position.z
      );
      pairs += 1;
    })
  );
  return sum / pairs;
};

// Gives the mean speed of a tank over 60 seconds
// Input: night level, seed
// Output: number
const meanSpeed = (night, seed) => {
  const random = seededRandom(seed);
  const tank = createTank(random);
  let sum = 0;

  for (let i = 0; i < 1800; i += 1) {
    stepMotion(tank, STEP, night, random);
    sum += tank.fish.reduce((total, f) => total + speedOf(f), 0);
  }
  return sum / 1800 / tank.fish.length;
};

test('fish stay inside the glass and under top speed for 10 minutes', () => {
  const random = seededRandom(1);
  const tank = createTank(random);

  for (let i = 0; i < 18000; i += 1) {
    if (i % 900 === 0) {
      dropFood(tank, between(random, -60, 60), random);
      tank.fish.forEach((f) => (f.energy = 0.5));
    }
    stepFood(tank, STEP, random);
    stepMotion(tank, STEP, 0, random);
    for (const fish of tank.fish) {
      const { x, y, z } = fish.position;
      assert.ok(Math.abs(x) < TANK.halfWidth, `x ${x}`);
      assert.ok(y > 0 && y < TANK.height, `y ${y}`);
      assert.ok(Math.abs(z) < TANK.halfDepth, `z ${z}`);
      assert.ok(speedOf(fish) <= SPECIES[fish.species].maxSpeed + 1e-9);
      assert.ok(Number.isFinite(fish.bend + fish.beatPhase + fish.thrust));
    }
  }
});

test('fish roam instead of staying at the glass', () => {
  const random = seededRandom(2);
  const tank = createTank(random);
  const visited = tank.fish.map(() => new Set());
  let nearSide = 0;

  for (let i = 0; i < 9000; i += 1) {
    stepMotion(tank, STEP, 0, random);
    tank.fish.forEach((fish, k) => {
      visited[k].add(Math.floor((fish.position.x + TANK.halfWidth) / 18));
      if (Math.abs(fish.position.x) > TANK.halfWidth - 6) nearSide += 1;
    });
  }
  assert.ok(visited.every((zones) => zones.size >= 3));
  assert.ok(nearSide / 9000 / tank.fish.length < 0.15);
});

test('scattered tetras gather into a school', () => {
  const random = seededRandom(3);
  const tank = createTank(random);
  let before;

  tank.fish = tank.fish.filter((f) => f.species === 'tetra');
  tank.fish.forEach((fish, i) => {
    fish.position = { x: -42 + i * 12, y: 15 + (i % 4) * 9, z: 0 };
  });
  before = meanDistance(tank.fish);
  for (let i = 0; i < 60 / STEP; i += 1) stepMotion(tank, STEP, 0, random);
  assert.ok(meanDistance(tank.fish) < before * 0.7);
});

test('fish swim much slower at night', () => {
  assert.ok(meanSpeed(1, 4) < 0.6 * meanSpeed(0, 4));
});

test('swimming alternates between bursts and glides', () => {
  const random = seededRandom(5);
  const tank = createTank(random);
  let bursts = 0;
  let glides = 0;

  for (let i = 0; i < 900; i += 1) {
    stepMotion(tank, STEP, 0, random);
    if (tank.fish[0].thrust > 0.8) bursts += 1;
    if (tank.fish[0].thrust < 0.2) glides += 1;
  }
  assert.ok(bursts > 30 && glides > 100, `${bursts} ${glides}`);
});

test('a dead fish floats to the surface and is then removed', () => {
  const random = seededRandom(6);
  const tank = createTank(random);
  const fish = tank.fish[0];

  fish.deadSeconds = 0;
  fish.position.y = 5;
  for (let i = 0; i < 60; i += 1) stepMotion(tank, 1, 0, random);
  assert.ok(fish.position.y > TANK.height - 3);
  assert.ok(tank.fish.includes(fish));
  for (let i = 0; i < 241; i += 1) stepMotion(tank, 1, 0, random);
  assert.ok(!tank.fish.includes(fish));
});

test('night level follows the clock', () => {
  assert.deepStrictEqual([0, 4.9, 20, 23.9].map(nightLevel), [1, 1, 1, 1]);
  assert.deepStrictEqual([7, 12, 18].map(nightLevel), [0, 0, 0]);
  assert.ok(Math.abs(nightLevel(6) - 0.5) < 1e-9);
  assert.ok(Math.abs(nightLevel(19) - 0.5) < 1e-9);
});
