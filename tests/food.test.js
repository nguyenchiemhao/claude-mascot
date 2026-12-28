import assert from 'assert';
import { dropFood, stepFood } from '../src/sim/food.js';
import { stepMotion } from '../src/sim/motion.js';
import { TANK } from '../src/sim/species.js';
import { createFish, createTank } from '../src/sim/tank.js';
import { seededRandom, test } from './helpers.js';

const STEP = 1 / 30;

// Builds a tank with one fish per given energy, all at the same place
// Input: random, speciesId, energies (array), position
// Output: tank
const tankAt = (random, speciesId, energies, position) => {
  const tank = createTank(random);

  tank.fish = energies.map((energy) => {
    const fish = createFish(tank, speciesId, { sex: 'f' }, random);
    return Object.assign(fish, { energy, position: { ...position } });
  });
  return tank;
};

// Runs food and motion together
// Input: tank, seconds, random, until (optional stop condition)
// Output: seconds that passed
const run = (tank, seconds, random, until = () => false) => {
  let time = 0;

  while (time < seconds && !until()) {
    stepFood(tank, STEP, random);
    stepMotion(tank, STEP, 0, random);
    time += STEP;
  }
  return time;
};

test('rapid clicks stop at 60 pellets and keep the first ones', () => {
  const random = seededRandom(1);
  const tank = createTank(random);
  let first;

  dropFood(tank, 0, random);
  first = tank.pellets.map((p) => p.id);
  assert.strictEqual(first.length, 5);
  for (let i = 0; i < 19; i += 1) dropFood(tank, 0, random);
  assert.strictEqual(tank.pellets.length, 60);
  assert.deepStrictEqual(
    tank.pellets.slice(0, 5).map((p) => p.id),
    first
  );
});

test('food dropped outside the glass lands inside', () => {
  const random = seededRandom(2);
  const tank = createTank(random);

  tank.fish = [];
  dropFood(tank, 999, random);
  dropFood(tank, -999, random);
  for (let i = 0; i < 60 / STEP; i += 1) stepFood(tank, STEP, random);
  for (const pellet of tank.pellets) {
    assert.ok(Math.abs(pellet.x) < TANK.halfWidth);
    assert.ok(Math.abs(pellet.z) < TANK.halfDepth);
    assert.strictEqual(pellet.y, 0.3);
  }
});

test('uneaten food dissolves after two minutes', () => {
  const random = seededRandom(3);
  const tank = createTank(random);

  tank.fish = [];
  dropFood(tank, 0, random);
  for (let i = 0; i < 119; i += 1) stepFood(tank, 1, random);
  assert.strictEqual(tank.pellets.length, 5);
  stepFood(tank, 2, random);
  assert.strictEqual(tank.pellets.length, 0);
});

test('hungry fish of every species reach food 20 cm away', () => {
  for (const species of ['tetra', 'platy', 'angelfish']) {
    for (let seed = 1; seed <= 10; seed += 1) {
      const random = seededRandom(seed);
      const tank = tankAt(random, species, [0.5], { x: 0, y: 30, z: 0 });

      tank.pellets = [{ id: 99, x: 20, y: 30, z: 0, ageSeconds: 0 }];
      run(tank, 15, random, () => tank.pellets.length === 0);
      assert.strictEqual(tank.pellets.length, 0, `${species} ${seed}`);
      assert.ok(tank.fish[0].energy > 0.5);
    }
  }
});

test('hungry fish pick food off the sand, even near the glass', () => {
  for (const species of ['tetra', 'platy', 'angelfish']) {
    const random = seededRandom(5);
    const tank = tankAt(random, species, [0.4], { x: 25, y: 20, z: 0 });

    tank.pellets = [{ id: 99, x: 49, y: 0.3, z: 9, ageSeconds: 0 }];
    run(tank, 60, random, () => tank.pellets.length === 0);
    assert.strictEqual(tank.pellets.length, 0, species);
    assert.ok(tank.fish[0].energy > 0.4, species);
  }
});

test('a full fish leaves food alone', () => {
  const random = seededRandom(6);
  const tank = tankAt(random, 'platy', [0.97], { x: 0, y: 30, z: 0 });

  tank.pellets = [{ id: 99, x: 5, y: 30, z: 0, ageSeconds: 0 }];
  run(tank, 30, random);
  assert.strictEqual(tank.pellets.length, 1);
});

test('the hungrier of two fish wins the food', () => {
  const random = seededRandom(7);
  const tank = tankAt(random, 'platy', [0.8, 0.2], { x: -20, y: 30, z: 0 });

  tank.fish.forEach((f) => Object.assign(f, { boldness: 0.5, pace: 1 }));
  tank.fish[1].position.z = 8;
  tank.pellets = [{ id: 99, x: 20, y: 40, z: 4, ageSeconds: 0 }];
  run(tank, 30, random, () => tank.pellets.length === 0);
  assert.strictEqual(tank.fish[0].energy, 0.8);
  assert.ok(tank.fish[1].energy > 0.2);
});

test('energy from food never passes 1', () => {
  const random = seededRandom(8);
  const tank = tankAt(random, 'tetra', [0.9], { x: 0, y: 30, z: 0 });

  tank.fish[0].feeding = true;
  tank.pellets = [{ id: 99, x: 3, y: 30, z: 0, ageSeconds: 0 }];
  run(tank, 15, random, () => tank.pellets.length === 0);
  assert.strictEqual(tank.fish[0].energy, 1);
});

test('a lone adult angelfish eats most of a pinch, even in a corner', () => {
  const spots = [
    { x: 0, z: 0 },
    { x: 49, z: 15 },
    { x: -49, z: -15 },
  ];

  for (const spot of spots) {
    for (let seed = 1; seed <= 8; seed += 1) {
      const random = seededRandom(seed);
      const start = { x: spot.x * 0.6, y: 25, z: spot.z * 0.5 };
      const tank = tankAt(random, 'angelfish', [0.5], start);

      tank.pellets = [-3, -1.5, 0, 1.5, 3].map((offset, i) => ({
        id: 90 + i,
        x: Math.max(-49.5, Math.min(49.5, spot.x + offset)),
        y: 35 + i,
        z: spot.z,
        ageSeconds: 0,
      }));
      // Keep it hungry, so only its skill decides how much it eats.
      run(tank, 110, random, () => {
        tank.fish[0].energy = 0.5;
        return tank.pellets.length === 0;
      });
      assert.ok(
        tank.pellets.length <= 1,
        `spot ${spot.x} seed ${seed}: ${tank.pellets.length} left`
      );
    }
  }
});
