import { PELLET_LIFE_SECONDS } from './food.js';
import { SPECIES, TANK } from './species.js';
import {
  BODY_GAP,
  between,
  clamp,
  createFish,
  fullLength,
  isAdult,
  keepInside,
} from './tank.js';

const DRAIN_PER_HOUR = 1 / 80;
const CRUISE = 0.2;
const AWAY_MIN_ENERGY = 0.05;
const AWAY_MAX_HOURS = 12;
const AWAY_STEP_HOURS = 0.25;
const GROWTH_PER_HOUR = 0.01155;
const GROWTH_MIN_ENERGY = 0.5;
const WEAK_ENERGY = 0.33;
const WEAK_VIGOR = 0.4;
const BREED_ENERGY = 0.7;
const BREED_COST = 0.2;
const BREED_MEAN_HOURS = 12;
const BREED_COOLDOWN_HOURS = 72;
const FRY_RATIO = 0.2;
const NEWCOMER_RATIO = 0.5;
const UNPAIRED_HOURS = 24;
const EMPTY_HOURS = 1;

const isAlive = (fish) => fish.deadSeconds === null;

// Gives how strong a fish is, from 0.4 (starving) to 1 (healthy)
// Input: fish
// Output: number
export const vigor = (fish) =>
  WEAK_VIGOR + (1 - WEAK_VIGOR) * clamp(fish.energy / WEAK_ENERGY, 0, 1);

// Uses up energy according to swimming speed
// Input: fish, hours, away (boolean)
// Output: none
const drainEnergy = (fish, hours, away) => {
  const { x, y, z } = fish.velocity;
  const effort = away
    ? CRUISE
    : Math.hypot(x, y, z) / SPECIES[fish.species].maxSpeed;
  const floor = away ? Math.min(fish.energy, AWAY_MIN_ENERGY) : 0;

  fish.energy = Math.max(
    floor,
    fish.energy - hours * DRAIN_PER_HOUR * (1 + 0.5 * effort)
  );
};

// Ages, feeds on reserves, grows and possibly kills one fish
// Input: fish, hours, away (boolean)
// Output: none
const advanceFish = (fish, hours, away) => {
  const missing = fullLength(fish) - fish.length;

  if (fish.energy > GROWTH_MIN_ENERGY) {
    fish.length += missing * (1 - Math.exp(-GROWTH_PER_HOUR * hours));
  }
  drainEnergy(fish, hours, away);
  fish.ageHours += hours;
  fish.breedCooldownHours = Math.max(0, fish.breedCooldownHours - hours);
  if (fish.energy <= 0 || fish.ageHours >= fish.lifespanHours) {
    fish.deadSeconds = 0;
  }
};

// Counts how many more fish of a species fit in the tank
// Input: tank, speciesId
// Output: number, 0 or more
const roomFor = (tank, speciesId) => {
  const living = tank.fish.filter(isAlive);
  const same = living.filter((fish) => fish.species === speciesId);

  return Math.max(
    0,
    Math.min(
      SPECIES[speciesId].limit - same.length,
      TANK.maxFish - living.length
    )
  );
};

// Lets one ready pair of a species breed
// Input: tank, speciesId, hours, random
// Output: none
const breed = (tank, speciesId, hours, random) => {
  const ready = tank.fish.filter(
    (fish) =>
      fish.species === speciesId &&
      isAlive(fish) &&
      isAdult(fish) &&
      fish.energy > BREED_ENERGY &&
      fish.breedCooldownHours === 0
  );
  const mother = ready.find((fish) => fish.sex === 'f');
  const father = ready.find((fish) => fish.sex === 'm');
  const room = roomFor(tank, speciesId);
  let brood;

  if (!mother || !father || room === 0) return;
  if (random() >= 1 - Math.exp(-hours / BREED_MEAN_HOURS)) return;

  brood = Math.min(room, 2 + Math.floor(random() * 3));
  for (let i = 0; i < brood; i += 1) {
    const fry = createFish(
      tank,
      speciesId,
      {
        sex: random() < 0.5 ? 'f' : 'm',
        lengthRatio: FRY_RATIO,
        parents: [mother, father],
      },
      random
    );

    fry.position = keepInside({
      x: mother.position.x + between(random, -2, 2),
      y: mother.position.y + between(random, -2, 2),
      z: mother.position.z + between(random, -2, 2),
    }, fry.length * BODY_GAP);
    tank.fish.push(fry);
  }
  mother.energy -= BREED_COST;
  mother.breedCooldownHours = BREED_COOLDOWN_HOURS;
};

// Adds one young fish from outside the tank
// Input: tank, speciesId, sex, random
// Output: none
const addNewcomer = (tank, speciesId, sex, random) => {
  tank.fish.push(
    createFish(tank, speciesId, { sex, lengthRatio: NEWCOMER_RATIO }, random)
  );
};

// Brings a missing sex to a species that cannot breed any more
// Input: tank, speciesId, hours, random
// Output: none
const replaceMissingSex = (tank, speciesId, hours, random) => {
  const missing = ['f', 'm'].filter(
    (sex) =>
      !tank.fish.some(
        (fish) =>
          fish.species === speciesId && isAlive(fish) && fish.sex === sex
      )
  );

  if (missing.length === 0) {
    tank.unpairedHours[speciesId] = 0;
    return;
  }
  tank.unpairedHours[speciesId] += hours;
  if (tank.unpairedHours[speciesId] < UNPAIRED_HOURS) return;
  if (roomFor(tank, speciesId) === 0) return;
  addNewcomer(
    tank,
    speciesId,
    missing[Math.floor(random() * missing.length)],
    random
  );
  tank.unpairedHours[speciesId] = 0;
};

// Restarts a tank in which every fish has died
// Input: tank, hours, random
// Output: none
const refillEmptyTank = (tank, hours, random) => {
  tank.emptyHours += hours;
  if (tank.emptyHours < EMPTY_HOURS) return;
  for (const speciesId of Object.keys(SPECIES)) {
    addNewcomer(tank, speciesId, 'f', random);
    addNewcomer(tank, speciesId, 'm', random);
    tank.unpairedHours[speciesId] = 0;
  }
  tank.emptyHours = 0;
};

// Moves the life of the whole tank forward
// Input: tank, hours, random, away (true for time the tank was not running)
// Output: none
export const advanceLife = (tank, hours, random, away = false) => {
  tank.fish.filter(isAlive).forEach((fish) => advanceFish(fish, hours, away));

  if (!tank.fish.some(isAlive)) {
    refillEmptyTank(tank, hours, random);
    return;
  }
  tank.emptyHours = 0;
  for (const speciesId of Object.keys(SPECIES)) {
    breed(tank, speciesId, hours, random);
    replaceMissingSex(tank, speciesId, hours, random);
  }
};

// Applies time that passed while the tank was not running
// Input: tank, gapSeconds (may be negative after a clock change), random
// Output: none
export const catchUp = (tank, gapSeconds, random) => {
  let hoursLeft = clamp(gapSeconds / 3600, 0, AWAY_MAX_HOURS);

  if (hoursLeft === 0) return;
  tank.fish = tank.fish.filter(isAlive);
  if (gapSeconds > PELLET_LIFE_SECONDS) tank.pellets = [];
  while (hoursLeft > 0) {
    const step = Math.min(hoursLeft, AWAY_STEP_HOURS);

    advanceLife(tank, step, random, true);
    hoursLeft -= step;
  }
};
