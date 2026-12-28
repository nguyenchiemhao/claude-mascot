import assert from 'assert';
import { dropFood, stepFood } from '../src/sim/food.js';
import { advanceLife } from '../src/sim/life.js';
import { stepMotion } from '../src/sim/motion.js';
import { between, createTank } from '../src/sim/tank.js';
import { loadTank, openStorage, saveTank } from '../src/storage.js';
import { seededRandom, test } from './helpers.js';

const KEY = 'fish-desk.tank';
const BACKUP_KEY = 'fish-desk.tank.backup';

// Builds an in-memory stand-in for localStorage
// Input: entries (object)
// Output: storage with getItem and setItem
const memoryStorage = (entries = {}) => ({
  entries,
  getItem: (key) => (key in entries ? entries[key] : null),
  setItem: (key, value) => {
    entries[key] = String(value);
  },
});

// Runs a function with console.error silenced and counts the calls
// Input: fn
// Output: number of logged errors
const countErrors = (fn) => {
  const original = console.error;
  let count = 0;

  console.error = () => (count += 1);
  try {
    fn();
  } finally {
    console.error = original;
  }
  return count;
};

test('a saved tank loads unchanged with the time gap', () => {
  const random = seededRandom(1);
  const storage = memoryStorage();
  const tank = createTank(random);

  dropFood(tank, 0, random);
  tank.fish[0].deadSeconds = 12;
  assert.strictEqual(saveTank(storage, tank, 1000000), true);
  const loaded = loadTank(storage, 1090000, random);
  assert.deepStrictEqual(loaded.tank, tank);
  assert.strictEqual(loaded.gapSeconds, 90);
});

test('a tank that has lived for weeks still loads', () => {
  const random = seededRandom(7);
  const storage = memoryStorage();
  const tank = createTank(random);

  for (let i = 0; i < 24 * 60; i += 1) {
    if (i % 12 === 0) dropFood(tank, between(random, -50, 50), random);
    if (i % 200 < 100) tank.fish.forEach((f) => (f.energy = 1));
    for (let k = 0; k < 10; k += 1) {
      stepFood(tank, 1 / 30, random);
      stepMotion(tank, 1 / 30, 0, random);
    }
    advanceLife(tank, 1, random);
    saveTank(storage, tank, i);
    assert.deepStrictEqual(loadTank(storage, i, random).tank, tank);
  }
});

test('a first start gives a new tank and no backup', () => {
  const storage = memoryStorage();
  const loaded = loadTank(storage, 5, seededRandom(2));

  assert.strictEqual(loaded.tank.fish.length, 13);
  assert.strictEqual(loaded.gapSeconds, 0);
  assert.deepStrictEqual(storage.entries, {});
});

test('unusable saves are backed up and replaced', () => {
  const change = (edit) => {
    const tank = createTank(seededRandom(3));

    edit(tank);
    return JSON.stringify({ savedAt: 1, tank });
  };
  const saves = {
    'broken JSON': '{"savedAt": 1, "tank"',
    null: 'null',
    'unknown species': change((t) => (t.fish[0].species = 'shark')),
    'inherited species name': change((t) => (t.fish[0].species = 'toString')),
    'null energy': change((t) => (t.fish[0].energy = null)),
    'energy out of range': change((t) => (t.fish[0].energy = 7)),
    'missing position': change((t) => delete t.fish[0].position),
    'null fish': change((t) => (t.fish[0] = null)),
    'text position': change((t) => (t.fish[0].position.x = '3')),
    'bad sex': change((t) => (t.fish[0].sex = 'x')),
    'other version': change((t) => (t.version = 2)),
    'too many pellets': change((t) => (t.pellets = Array(61).fill({}))),
    'missing counters': change((t) => delete t.unpairedHours),
    'reused next id': change((t) => (t.nextId = 1)),
  };

  for (const [name, text] of Object.entries(saves)) {
    const storage = memoryStorage({ [KEY]: text });
    let loaded;

    assert.strictEqual(
      countErrors(() => (loaded = loadTank(storage, 9, seededRandom(4)))),
      1,
      name
    );
    assert.strictEqual(loaded.tank.fish.length, 13, name);
    assert.strictEqual(loaded.tank.fish[0].energy, 0.8, name);
    assert.strictEqual(storage.entries[BACKUP_KEY], text, name);
  }
});

test('a save from the future counts as no gap', () => {
  const random = seededRandom(5);
  const storage = memoryStorage();

  saveTank(storage, createTank(random), 9000000);
  assert.strictEqual(loadTank(storage, 1000, random).gapSeconds, 0);
});

test('blocked or full storage never throws', () => {
  const random = seededRandom(6);
  const blocked = {
    getItem: () => {
      throw new Error('blocked');
    },
    setItem: () => {
      throw new Error('full');
    },
  };
  let saved;
  let loaded;

  const errors = countErrors(() => {
    saved = saveTank(blocked, createTank(random), 1);
    loaded = loadTank(blocked, 1, random);
  });
  assert.strictEqual(saved, false);
  assert.strictEqual(loaded.tank.fish.length, 13);
  assert.strictEqual(errors, 2);
});

test('storage that cannot even be reached still gives a tank', () => {
  let loaded;

  const errors = countErrors(() => {
    const storage = openStorage(() => {
      throw new Error('SecurityError');
    });
    loaded = loadTank(storage, 1, seededRandom(8));
  });
  assert.strictEqual(loaded.tank.fish.length, 13);
  assert.strictEqual(loaded.canSave, false);
  assert.strictEqual(errors, 1);
});

test('a save that could not be read or backed up is not overwritten', () => {
  const full = memoryStorage({ [KEY]: 'broken' });
  const good = memoryStorage({ [KEY]: 'broken' });

  full.setItem = () => {
    throw new Error('full');
  };
  countErrors(() => {
    assert.strictEqual(loadTank(full, 1, seededRandom(9)).canSave, false);
    assert.strictEqual(loadTank(good, 1, seededRandom(9)).canSave, true);
  });
  assert.strictEqual(
    loadTank(memoryStorage(), 1, seededRandom(9)).canSave,
    true
  );
});
