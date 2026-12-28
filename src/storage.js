import { SPECIES, TANK } from './sim/species.js';
import { createTank } from './sim/tank.js';

const KEY = 'fish-desk.tank';
const BACKUP_KEY = 'fish-desk.tank.backup';
const VERSION = 1;
const MAX_PELLETS = 60;
const MAX_BODIES = 200;

// Allowed range of every plain number on a fish
const FISH_RANGES = {
  id: [1, Infinity],
  ageHours: [0, Infinity],
  lifespanHours: [1, Infinity],
  length: [0.1, 50],
  sizeFactor: [0.5, 1.5],
  hue: [0.5, 1.5],
  energy: [0, 1],
  breedCooldownHours: [0, 72],
  boldness: [0, 1],
  pace: [0.5, 1.5],
  depth: [0, 1],
  wander: [-10, 10],
  thrust: [-0.01, 1.01],
  beatPhase: [0, 10],
  bend: [-1.01, 1.01],
};
const PELLET_RANGES = {
  id: [1, Infinity],
  x: [-TANK.halfWidth, TANK.halfWidth],
  y: [0, TANK.height],
  z: [-TANK.halfDepth, TANK.halfDepth],
  ageSeconds: [0, 120],
};
const SPEED_RANGE = [-50, 50];

// Checks one number
// Input: value, [min, max]
// Output: boolean
const isWithin = (value, [min, max]) =>
  Number.isFinite(value) && value >= min && value <= max;

// Checks every listed number of an object
// Input: item, ranges (object of [min, max])
// Output: boolean
const hasNumbers = (item, ranges) =>
  item !== null &&
  typeof item === 'object' &&
  Object.entries(ranges).every(([name, range]) => isWithin(item[name], range));

// Checks one saved fish
// Input: fish (anything)
// Output: boolean
const isValidFish = (fish) =>
  hasNumbers(fish, FISH_RANGES) &&
  Object.keys(SPECIES).includes(fish.species) &&
  ['f', 'm'].includes(fish.sex) &&
  typeof fish.feeding === 'boolean' &&
  typeof fish.bursting === 'boolean' &&
  (fish.deadSeconds === null || isWithin(fish.deadSeconds, [0, 300])) &&
  hasNumbers(fish.position, {
    x: PELLET_RANGES.x,
    y: PELLET_RANGES.y,
    z: PELLET_RANGES.z,
  }) &&
  hasNumbers(fish.velocity, {
    x: SPEED_RANGE,
    y: SPEED_RANGE,
    z: SPEED_RANGE,
  });

// Checks a saved tank
// Input: tank (anything)
// Output: boolean
const isValidTank = (tank) => {
  const counters = {};

  Object.keys(SPECIES).forEach((id) => (counters[id] = [0, Infinity]));
  return (
    hasNumbers(tank, { nextId: [1, Infinity], emptyHours: [0, Infinity] }) &&
    tank.version === VERSION &&
    Array.isArray(tank.fish) &&
    tank.fish.length <= MAX_BODIES &&
    tank.fish.every(isValidFish) &&
    Array.isArray(tank.pellets) &&
    tank.pellets.length <= MAX_PELLETS &&
    tank.pellets.every((pellet) => hasNumbers(pellet, PELLET_RANGES)) &&
    [...tank.fish, ...tank.pellets].every(({ id }) => id < tank.nextId) &&
    hasNumbers(tank.unpairedHours, counters)
  );
};

// Reads a save
// Input: text (string)
// Output: { savedAt, tank }; throws when it is unusable
const parseSave = (text) => {
  const save = JSON.parse(text);

  if (!hasNumbers(save, { savedAt: [0, Infinity] }) || !isValidTank(save.tank))
    throw new Error('the saved tank is not valid');
  return save;
};

// Saves the tank
// Input: storage (localStorage), tank, nowMs
// Output: true when it was stored
export const saveTank = (storage, tank, nowMs) => {
  try {
    storage.setItem(KEY, JSON.stringify({ savedAt: nowMs, tank }));
    return true;
  } catch (error) {
    console.error('Could not save the tank', error);
    return false;
  }
};

// Gets the browser storage, which may refuse even to be looked at
// Input: open (function that returns localStorage)
// Output: storage, or a stand-in that reports the refusal when it is read
export const openStorage = (open) => {
  try {
    return open();
  } catch (error) {
    return {
      getItem: () => {
        throw error;
      },
    };
  }
};

// Loads the tank, or starts a new one and keeps an unusable save as a backup
// Input: storage (from openStorage), nowMs, random
// Output: { tank, gapSeconds, canSave }; canSave is false when saving would
//   destroy an old save that is not backed up
export const loadTank = (storage, nowMs, random) => {
  let text = null;
  let canSave = true;

  try {
    text = storage.getItem(KEY);
    if (text !== null) {
      const { savedAt, tank } = parseSave(text);

      return {
        tank,
        gapSeconds: Math.max(0, (nowMs - savedAt) / 1000),
        canSave,
      };
    }
  } catch (error) {
    console.error('Could not load the tank, starting a new one', error);
    canSave = backUp(storage, text);
  }
  return { tank: createTank(random), gapSeconds: 0, canSave };
};

// Keeps an unusable save under the backup key
// Input: storage, text (string, or null when nothing could be read)
// Output: true when the save is safe under the backup key
const backUp = (storage, text) => {
  if (text === null) return false;
  try {
    storage.setItem(BACKUP_KEY, text);
    return true;
  } catch (error) {
    console.error('Could not back up the old tank', error);
    return false;
  }
};
