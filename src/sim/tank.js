import { SPECIES, TANK } from './species.js';

// Share of its length that a fish keeps from the glass
export const BODY_GAP = 0.3;

const ADULT_RATIO = 0.8;
const TRAIT_MIN = 0.85;
const TRAIT_MAX = 1.15;

// Limits a number to a range
// Input: value, min, max (numbers)
// Output: number
export const clamp = (value, min, max) => Math.min(max, Math.max(min, value));

// Picks a random number in a range
// Input: random (function), min, max (numbers)
// Output: number
export const between = (random, min, max) => min + (max - min) * random();

// Limits a position to the inside of the glass
// Input: position { x, y, z }, gap (cm to keep from every side)
// Output: new position
export const keepInside = ({ x, y, z }, gap) => ({
  x: clamp(x, gap - TANK.halfWidth, TANK.halfWidth - gap),
  y: clamp(y, gap, TANK.height - gap),
  z: clamp(z, gap - TANK.halfDepth, TANK.halfDepth - gap),
});

// Picks a trait near 1, or near the parents' mean when there are parents
// Input: name (string), parents (fish array or undefined), random (function)
// Output: number
const pickTrait = (name, parents, random) => {
  let mean;

  if (!parents) return between(random, 0.9, 1.1);
  mean = (parents[0][name] + parents[1][name]) / 2;
  return clamp(mean * between(random, 0.95, 1.05), TRAIT_MIN, TRAIT_MAX);
};

// Gives the full-grown length of one fish
// Input: fish
// Output: length in cm
export const fullLength = (fish) =>
  SPECIES[fish.species].adultLength * fish.sizeFactor;

// Gives the direction a fish faces
// Input: fish
// Output: unit vector { x, y, z }
export const headingOf = ({ velocity: { x, y, z } }) => {
  const speed = Math.hypot(x, y, z);

  if (speed < 1e-6) return { x: 1, y: 0, z: 0 };
  return { x: x / speed, y: y / speed, z: z / speed };
};

// Tells whether a fish is grown enough to breed
// Input: fish
// Output: boolean
export const isAdult = (fish) => fish.length >= ADULT_RATIO * fullLength(fish);

// Builds a fish; the caller adds it to the tank
// Input: tank, speciesId, options { sex, lengthRatio, parents }, random
// Output: fish
export const createFish = (tank, speciesId, options, random) => {
  const { sex, lengthRatio = 1, parents } = options;
  const species = SPECIES[speciesId];
  const direction = random() < 0.5 ? -1 : 1;
  const depth = between(random, ...species.depthRange);
  const fish = {
    id: tank.nextId,
    species: speciesId,
    sex,
    ageHours: 0,
    lifespanHours: species.lifespanDays * 24 * between(random, 0.8, 1.2),
    length: 0,
    sizeFactor: pickTrait('sizeFactor', parents, random),
    hue: pickTrait('hue', parents, random),
    energy: 0.8,
    feeding: false,
    breedCooldownHours: 0,
    boldness: random(),
    pace: between(random, 0.85, 1.15),
    depth,
    position: {
      x: between(random, -0.8, 0.8) * TANK.halfWidth,
      y: depth * TANK.height,
      z: between(random, -0.6, 0.6) * TANK.halfDepth,
    },
    velocity: { x: direction * species.maxSpeed * 0.2, y: 0, z: 0 },
    wander: between(random, 0, 2 * Math.PI),
    thrust: 0,
    bursting: false,
    beatPhase: between(random, 0, 2 * Math.PI),
    bend: 0,
    deadSeconds: null,
  };

  fish.length = fullLength(fish) * lengthRatio;
  tank.nextId += 1;
  return fish;
};

// Builds a new tank with its starting fish
// Input: random (function)
// Output: tank
export const createTank = (random) => {
  const tank = {
    version: 1,
    fish: [],
    pellets: [],
    nextId: 1,
    emptyHours: 0,
    unpairedHours: {},
  };

  for (const [id, species] of Object.entries(SPECIES)) {
    tank.unpairedHours[id] = 0;
    for (let i = 0; i < species.start; i += 1) {
      const sex = i % 2 === 0 ? 'f' : 'm';
      const fish = createFish(tank, id, { sex }, random);

      fish.ageHours = fish.lifespanHours * between(random, 0.2, 0.5);
      tank.fish.push(fish);
    }
  }
  return tank;
};
