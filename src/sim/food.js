import { TANK } from './species.js';
import { between, clamp, headingOf } from './tank.js';

export const PELLET_LIFE_SECONDS = 120;

const MAX_PELLETS = 60;
const PELLETS_PER_DROP = 5;
const SPREAD = 3;
const GLASS_GAP = 4;
const SINK_SPEED = 3;
const DRIFT_SPEED = 0.8;
const SAND_LEVEL = 0.3;
const HUNGRY_ENERGY = 0.85;
const FULL_ENERGY = 0.95;
const PELLET_ENERGY = 0.3;
const BITE_DISTANCE = 1.5;

// Keeps a pellet away from the glass
// Input: pellet
// Output: none
const keepInside = (pellet) => {
  const maxX = TANK.halfWidth - GLASS_GAP;
  const maxZ = TANK.halfDepth - GLASS_GAP;

  pellet.x = clamp(pellet.x, -maxX, maxX);
  pellet.z = clamp(pellet.z, -maxZ, maxZ);
};

// Drops a pinch of food at the surface
// Input: tank, x (cm from the centre), random
// Output: none
export const dropFood = (tank, x, random) => {
  const room = MAX_PELLETS - tank.pellets.length;
  const z = between(random, -0.5, 0.5) * TANK.halfDepth;

  for (let i = 0; i < Math.min(room, PELLETS_PER_DROP); i += 1) {
    const pellet = {
      id: tank.nextId,
      x: x + between(random, -SPREAD, SPREAD),
      y: TANK.height - between(random, 0, 1),
      z: z + between(random, -SPREAD, SPREAD),
      ageSeconds: 0,
    };

    keepInside(pellet);
    tank.nextId += 1;
    tank.pellets.push(pellet);
  }
};

// Gives the position of a fish's mouth
// Input: fish
// Output: { x, y, z }
export const mouthOf = (fish) => {
  const heading = headingOf(fish);
  const reach = fish.length / 2;

  return {
    x: fish.position.x + heading.x * reach,
    y: fish.position.y + heading.y * reach,
    z: fish.position.z + heading.z * reach,
  };
};

// Updates whether a fish wants to eat
// Input: fish
// Output: none
const updateAppetite = (fish) => {
  if (fish.energy < HUNGRY_ENERGY) fish.feeding = true;
  if (fish.energy >= FULL_ENERGY) fish.feeding = false;
};

// Lets a fish eat one pellet within reach
// Input: tank, fish
// Output: none
const eat = (tank, fish) => {
  const mouth = mouthOf(fish);
  const index = tank.pellets.findIndex(
    (p) =>
      Math.hypot(p.x - mouth.x, p.y - mouth.y, p.z - mouth.z) <= BITE_DISTANCE
  );

  if (index < 0) return;
  tank.pellets.splice(index, 1);
  fish.energy = Math.min(1, fish.energy + PELLET_ENERGY);
};

// Sinks, dissolves and serves the food
// Input: tank, seconds, random
// Output: none
export const stepFood = (tank, seconds, random) => {
  for (const pellet of tank.pellets) {
    pellet.ageSeconds += seconds;
    if (pellet.y <= SAND_LEVEL) continue;
    pellet.y = Math.max(SAND_LEVEL, pellet.y - SINK_SPEED * seconds);
    pellet.x += between(random, -1, 1) * DRIFT_SPEED * seconds;
    pellet.z += between(random, -1, 1) * DRIFT_SPEED * seconds;
    keepInside(pellet);
  }
  tank.pellets = tank.pellets.filter((p) => p.ageSeconds < PELLET_LIFE_SECONDS);

  for (const fish of tank.fish) {
    if (fish.deadSeconds !== null) continue;
    updateAppetite(fish);
    if (fish.feeding) eat(tank, fish);
  }
};
