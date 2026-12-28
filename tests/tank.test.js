import assert from 'assert';
import { SPECIES } from '../src/sim/species.js';
import { createFish, createTank, isAdult } from '../src/sim/tank.js';
import { seededRandom, test } from './helpers.js';

test('a new tank holds the starting fish with unique ids', () => {
  const tank = createTank(seededRandom(1));
  const count = (id) => tank.fish.filter((f) => f.species === id).length;

  assert.deepStrictEqual(
    [count('tetra'), count('platy'), count('angelfish')],
    [8, 3, 2]
  );
  assert.strictEqual(new Set(tank.fish.map((f) => f.id)).size, 13);
});

test('a new tank holds adults of both sexes of each species', () => {
  const tank = createTank(seededRandom(2));

  for (const id of Object.keys(SPECIES)) {
    const sexes = tank.fish.filter((f) => f.species === id).map((f) => f.sex);
    assert.ok(sexes.includes('m') && sexes.includes('f'), id);
  }
  assert.ok(tank.fish.every(isAdult));
});

test('a tank survives a JSON round trip unchanged', () => {
  const tank = createTank(seededRandom(3));

  assert.deepStrictEqual(JSON.parse(JSON.stringify(tank)), tank);
});

test('lifespans stay within 20% of the species value', () => {
  const random = seededRandom(4);
  const tank = createTank(random);

  for (let i = 0; i < 200; i += 1) {
    const fish = createFish(tank, 'tetra', { sex: 'm' }, random);
    assert.ok(Math.abs(fish.lifespanHours / (30 * 24) - 1) <= 0.2);
  }
});

test('a child takes after both parents', () => {
  const random = seededRandom(5);
  const tank = createTank(random);
  const mother = createFish(tank, 'platy', { sex: 'f' }, random);
  const father = createFish(tank, 'platy', { sex: 'm' }, random);
  const child = createFish(
    tank,
    'platy',
    { sex: 'f', lengthRatio: 0.2, parents: [mother, father] },
    random
  );

  for (const trait of ['hue', 'sizeFactor']) {
    const mean = (mother[trait] + father[trait]) / 2;
    assert.ok(Math.abs(child[trait] / mean - 1) <= 0.1, trait);
  }
  assert.ok(!isAdult(child));
});
