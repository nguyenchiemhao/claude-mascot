import assert from 'assert';
import { advanceLife, catchUp, vigor } from '../src/sim/life.js';
import { SPECIES, TANK } from '../src/sim/species.js';
import { createFish, createTank, fullLength, isAdult } from '../src/sim/tank.js';
import { seededRandom, test } from './helpers.js';

const HOUR = 3600;

// Builds a tank holding only the given fish
// Input: random, specs (array of [speciesId, options])
// Output: tank
const tankWith = (random, specs) => {
  const tank = createTank(random);

  tank.fish = specs.map(([id, options]) =>
    createFish(tank, id, options, random)
  );
  return tank;
};

// Advances life in one-hour steps
// Input: tank, hours, random, energy (kept on living fish when given)
// Output: none
const live = (tank, hours, random, energy) => {
  for (let i = 0; i < hours; i += 1) {
    if (energy !== undefined) tank.fish.forEach((f) => (f.energy = energy));
    advanceLife(tank, 1, random);
  }
};

const livingOf = (tank, id) =>
  tank.fish.filter((f) => f.species === id && f.deadSeconds === null);

test('an unfed fish starves at about 72 hours', () => {
  const random = seededRandom(1);
  const tank = tankWith(random, [['tetra', { sex: 'm' }]]);
  const fish = tank.fish[0];

  fish.energy = 1;
  live(tank, 70, random);
  assert.strictEqual(fish.deadSeconds, null);
  live(tank, 5, random);
  assert.strictEqual(fish.deadSeconds, 0);
});

test('a well-fed fry becomes adult after about 5 days', () => {
  const random = seededRandom(2);
  const tank = tankWith(random, [['platy', { sex: 'm', lengthRatio: 0.2 }]]);

  live(tank, 115, random, 0.9);
  assert.ok(!isAdult(tank.fish[0]));
  live(tank, 10, random, 0.9);
  assert.ok(isAdult(tank.fish[0]));
  assert.ok(tank.fish[0].length < fullLength(tank.fish[0]));
});

test('a hungry fry does not grow', () => {
  const random = seededRandom(3);
  const tank = tankWith(random, [['platy', { sex: 'm', lengthRatio: 0.2 }]]);
  const before = tank.fish[0].length;

  live(tank, 24, random, 0.4);
  assert.strictEqual(tank.fish[0].length, before);
});

test('a fish dies when it reaches its lifespan', () => {
  const random = seededRandom(4);
  const tank = tankWith(random, [['tetra', { sex: 'm' }]]);
  const fish = tank.fish[0];

  fish.ageHours = fish.lifespanHours - 1.5;
  live(tank, 1, random, 1);
  assert.strictEqual(fish.deadSeconds, null);
  live(tank, 1, random, 1);
  assert.strictEqual(fish.deadSeconds, 0);
});

test('a fed pair breeds 2 to 4 fry, then the female waits 72 hours', () => {
  const random = seededRandom(5);
  const tank = tankWith(random, [
    ['tetra', { sex: 'f' }],
    ['tetra', { sex: 'm' }],
  ]);
  let hours = 0;

  while (livingOf(tank, 'tetra').length === 2 && hours < 240) {
    live(tank, 1, random, 0.9);
    hours += 1;
  }
  const brood = livingOf(tank, 'tetra').length - 2;
  assert.ok(brood >= 2 && brood <= 4, `brood ${brood}`);
  assert.strictEqual(tank.fish[0].breedCooldownHours, 72);
  live(tank, 71, random, 0.9);
  assert.strictEqual(livingOf(tank, 'tetra').length, 2 + brood);
});

test('fry born in a corner are inside the glass', () => {
  const corner = { x: TANK.halfWidth - 1, y: 1, z: TANK.halfDepth - 1 };

  for (let seed = 1; seed <= 10; seed += 1) {
    const random = seededRandom(seed);
    const tank = tankWith(random, [
      ['tetra', { sex: 'f' }],
      ['tetra', { sex: 'm' }],
    ]);

    tank.fish[0].position = corner;
    live(tank, 100, random, 0.9);
    assert.ok(tank.fish.length > 2);
    for (const { position: p } of tank.fish) {
      assert.ok(Math.abs(p.x) <= TANK.halfWidth);
      assert.ok(p.y >= 0 && p.y <= TANK.height);
      assert.ok(Math.abs(p.z) <= TANK.halfDepth);
    }
  }
});

test('a hungry pair does not breed', () => {
  const random = seededRandom(6);
  const tank = tankWith(random, [
    ['tetra', { sex: 'f' }],
    ['tetra', { sex: 'm' }],
  ]);

  live(tank, 200, random, 0.6);
  assert.strictEqual(livingOf(tank, 'tetra').length, 2);
});

test('limits hold over 60 fed days and the tank stays populated', () => {
  const random = seededRandom(7);
  const tank = createTank(random);

  for (let day = 0; day < 60; day += 1) {
    live(tank, 24, random, 0.9);
    tank.fish = tank.fish.filter((f) => f.deadSeconds === null);
    assert.ok(tank.fish.length <= TANK.maxFish && tank.fish.length > 0);
    for (const [id, species] of Object.entries(SPECIES)) {
      assert.ok(livingOf(tank, id).length <= species.limit, id);
    }
  }
});

test('a species with only males gains one female after 24 hours', () => {
  const random = seededRandom(8);
  const tank = tankWith(random, [['platy', { sex: 'm' }]]);

  live(tank, 23, random, 0.9);
  assert.strictEqual(livingOf(tank, 'platy').length, 1);
  live(tank, 1, random, 0.9);
  assert.deepStrictEqual(
    livingOf(tank, 'platy').map((f) => f.sex),
    ['m', 'f']
  );
  assert.ok(!isAdult(tank.fish.find((f) => f.sex === 'f')));
});

test('a single-sex species at its limit gains nothing until there is room', () => {
  const random = seededRandom(9);
  const male = ['angelfish', { sex: 'm' }];
  const tank = tankWith(random, [male, male, male]);

  live(tank, 48, random, 0.9);
  assert.strictEqual(livingOf(tank, 'angelfish').length, 3);
  tank.fish[0].deadSeconds = 0;
  live(tank, 1, random, 0.9);
  assert.strictEqual(
    livingOf(tank, 'angelfish').filter((f) => f.sex === 'f').length,
    1
  );
});

test('an empty tank gains a young pair of every species after an hour', () => {
  const random = seededRandom(10);
  const tank = tankWith(random, []);

  advanceLife(tank, 0.5, random);
  assert.strictEqual(tank.fish.length, 0);
  advanceLife(tank, 0.5, random);
  assert.strictEqual(tank.fish.length, 6);
  for (const id of Object.keys(SPECIES)) {
    assert.deepStrictEqual(
      livingOf(tank, id).map((f) => f.sex).sort(),
      ['f', 'm']
    );
  }
});

test('a long gap ages fish by 12 hours and starves none', () => {
  const random = seededRandom(11);
  const tank = createTank(random);
  const originals = [...tank.fish];
  const ages = originals.map((f) => f.ageHours);

  originals.forEach((f) => (f.energy = 0.1));
  catchUp(tank, 30 * 24 * HOUR, random);
  originals.forEach((fish, i) => {
    assert.strictEqual(fish.deadSeconds, null);
    assert.ok(fish.energy >= 0.05);
    assert.ok(Math.abs(fish.ageHours - ages[i] - 12) < 1e-6);
  });
});

test('time away never raises energy', () => {
  const random = seededRandom(12);
  const tank = createTank(random);

  tank.fish[0].energy = 0.03;
  catchUp(tank, HOUR, random);
  assert.strictEqual(tank.fish[0].energy, 0.03);
});

test('a negative gap changes nothing', () => {
  const random = seededRandom(13);
  const tank = createTank(random);
  const before = JSON.stringify(tank);

  catchUp(tank, -5 * HOUR, random);
  assert.strictEqual(JSON.stringify(tank), before);
});

test('time away clears bodies and old food', () => {
  const random = seededRandom(14);
  const tank = createTank(random);

  tank.fish[0].deadSeconds = 10;
  tank.pellets.push({ id: 99, x: 0, y: 5, z: 0, ageSeconds: 0 });
  catchUp(tank, 60, random);
  assert.strictEqual(tank.pellets.length, 1);
  assert.strictEqual(tank.fish.length, 12);
  catchUp(tank, 121, random);
  assert.strictEqual(tank.pellets.length, 0);
});

test('vigor falls from 1 to 0.4 only when a fish is weak', () => {
  assert.strictEqual(vigor({ energy: 0.33 }), 1);
  assert.strictEqual(vigor({ energy: 0 }), 0.4);
  assert.ok(vigor({ energy: 0.1 }) < vigor({ energy: 0.2 }));
});
