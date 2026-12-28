import { vigor } from './life.js';
import { SPECIES, TANK } from './species.js';
import { BODY_GAP, between, clamp, headingOf, keepInside } from './tank.js';

const TAU = 2 * Math.PI;
const CRUISE_SHARE = 0.25;
const CHASE_SHARE = 0.8;
const CRUISE_AGILITY = 0.5;
const MIN_SPEED = 0.5;
const NIGHT_SPEED = 0.35;
const MAX_PITCH = (35 * Math.PI) / 180;
const LOOK_AHEAD_SECONDS = 0.7;
const SCHOOL_RANGE = 45;
const FLOAT_SPEED = 2;
const BODY_REMOVED_SECONDS = 300;

const NOWHERE = { x: 0, y: 0, z: 0 };

const add = (a, b, scale = 1) => ({
  x: a.x + b.x * scale,
  y: a.y + b.y * scale,
  z: a.z + b.z * scale,
});
const minus = (a, b) => add(a, b, -1);
const size = ({ x, y, z }) => Math.hypot(x, y, z);
const wrapAngle = (angle) => Math.atan2(Math.sin(angle), Math.cos(angle));

// Gives a smooth 0 to 1 step between two values
// Input: value, from, to (numbers)
// Output: number
const smoothStep = (value, from, to) => {
  const share = clamp((value - from) / (to - from), 0, 1);

  return share * share * (3 - 2 * share);
};

// Gives how dark it is for an hour of the day
// Input: hourOfDay (0 to 24, may have a fraction)
// Output: number from 0 (day) to 1 (night)
export const nightLevel = (hourOfDay) =>
  hourOfDay < 12
    ? 1 - smoothStep(hourOfDay, 5, 7)
    : smoothStep(hourOfDay, 18, 20);

// Pushes a fish away from one pair of opposite walls
// Input: position, velocity on one axis, min, max, margin
// Output: push from -1 to 1
const wallPush = (position, velocity, min, max, margin) => {
  const ahead = position + velocity * LOOK_AHEAD_SECONDS;
  const nearMin = clamp((min + margin - ahead) / margin, 0, 1);
  const nearMax = clamp((ahead - max + margin) / margin, 0, 1);

  return nearMin - nearMax;
};

// Steers away from glass, sand and surface
// Input: fish
// Output: vector
const avoidGlass = (fish) => {
  const { position: p, velocity: v } = fish;
  const margin = 8 + fish.length * 0.6;

  return {
    x: wallPush(p.x, v.x, -TANK.halfWidth, TANK.halfWidth, margin),
    y: wallPush(p.y, v.y, 0, TANK.height, margin * 0.7),
    z: wallPush(p.z, v.z, -TANK.halfDepth, TANK.halfDepth, margin * 0.7),
  };
};

// Steers away from fish that are too close
// Input: fish, living (fish array)
// Output: vector
const avoidNeighbours = (fish, living) => {
  let push = NOWHERE;

  for (const other of living) {
    const away = minus(fish.position, other.position);
    const distance = size(away);
    const room = (fish.length + other.length) * 0.6;

    if (other === fish || distance >= room || distance === 0) continue;
    push = add(push, away, (1 - distance / room) / distance);
  }
  return push;
};

// Finds the nearest pellet a feeding fish can sense
// Input: fish, pellets
// Output: { pellet, distance } or null
const senseFood = (fish, pellets) => {
  const range = (25 + 60 * (1 - fish.energy)) * (0.7 + 0.6 * fish.boldness);
  let best = null;

  if (!fish.feeding) return null;
  for (const pellet of pellets) {
    const distance = size(minus(pellet, fish.position));

    if (distance <= range && (!best || distance < best.distance)) {
      best = { pellet, distance };
    }
  }
  return best;
};

// Steers a schooling fish toward and along with its own kind
// Input: fish, living (fish array)
// Output: vector
const joinSchool = (fish, living) => {
  let centre = NOWHERE;
  let course = NOWHERE;
  let count = 0;
  let toCentre;

  if (!SPECIES[fish.species].schooling) return course;
  for (const other of living) {
    if (other === fish || other.species !== fish.species) continue;
    if (size(minus(other.position, fish.position)) > SCHOOL_RANGE) continue;
    centre = add(centre, other.position);
    course = add(course, headingOf(other));
    count += 1;
  }
  if (count === 0) return course;
  toCentre = minus(add(NOWHERE, centre, 1 / count), fish.position);
  return add(add(NOWHERE, course, 0.8 / count), toCentre, 0.06);
};

// Drifts along a slowly changing course at the fish's own depth
// Input: fish, seconds, night, random
// Output: vector
const wander = (fish, seconds, night, random) => {
  const depth = fish.depth * TANK.height * (1 - 0.5 * night);

  fish.wander = wrapAngle(
    fish.wander + between(random, -1, 1) * Math.sqrt(seconds) * 0.6
  );
  return {
    x: Math.cos(fish.wander),
    y: clamp((depth - fish.position.y) / 25, -0.5, 0.5),
    z: Math.sin(fish.wander) * 0.4,
  };
};

// Adds steering vectors in order until the budget of 1 is used up
// Input: forces (array of vectors, most important first)
// Output: vector no longer than 1
const combine = (forces) => {
  let total = NOWHERE;
  let budget = 1;

  for (const force of forces) {
    const strength = Math.min(size(force), budget);

    if (strength <= 0) continue;
    total = add(total, force, strength / size(force));
    budget -= strength;
  }
  return total;
};

// Turns a fish toward a direction within its turn limits
// Input: fish, direction (vector), agility (share of top turn rate), seconds
// Output: new unit heading
const turn = (fish, direction, agility, seconds) => {
  const heading = headingOf(fish);
  const topStep = (2 + 12 / fish.length) * seconds;
  const maxStep = topStep * agility;
  const yaw = Math.atan2(heading.z, heading.x);
  const pitch = Math.asin(clamp(heading.y, -1, 1));
  const flat = Math.hypot(direction.x, direction.z);
  const wantedPitch = Math.atan2(direction.y, flat);
  const yawStep = clamp(
    wrapAngle(Math.atan2(direction.z, direction.x) - yaw),
    -maxStep,
    maxStep
  );
  const newPitch = clamp(
    pitch + clamp(wantedPitch - pitch, -maxStep, maxStep),
    -MAX_PITCH,
    MAX_PITCH
  );
  const ease = 1 - Math.exp(-8 * seconds);

  fish.bend += (yawStep / topStep - fish.bend) * ease;
  return {
    x: Math.cos(yaw + yawStep) * Math.cos(newPitch),
    y: Math.sin(newPitch),
    z: Math.sin(yaw + yawStep) * Math.cos(newPitch),
  };
};

// Changes speed with tail bursts and drag
// Input: fish, wanted speed, seconds
// Output: new speed
const swimSpeed = (fish, wanted, seconds) => {
  const { maxSpeed } = SPECIES[fish.species];
  const speed = size(fish.velocity);
  const ease = 1 - Math.exp(-10 * seconds);
  const drag = 0.35 * speed + (1.2 * speed * speed) / maxSpeed;

  if (speed < wanted * 0.65) fish.bursting = true;
  if (speed > wanted * 1.35) fish.bursting = false;
  fish.thrust += ((fish.bursting ? 1 : 0) - fish.thrust) * ease;
  fish.beatPhase =
    (fish.beatPhase +
      (TAU * seconds * (0.4 + 3.6 * fish.thrust) * 8) / (fish.length + 2)) %
    TAU;
  return clamp(
    speed + (fish.thrust * maxSpeed - drag) * seconds,
    MIN_SPEED,
    maxSpeed
  );
};

// Decides how to take a pellet with the mouth, which is ahead of the body
// Input: fish, food { pellet, distance }
// Output: { direction (vector), speed (cm/s), isLeaving (boolean) }
const approachFood = (fish, { pellet, distance }) => {
  const toPellet = minus(pellet, fish.position);
  const heading = headingOf(fish);
  const reach = fish.length / 2;
  const flat = Math.hypot(toPellet.x, toPellet.z);
  const facing =
    (toPellet.x * heading.x + toPellet.z * heading.z) /
    Math.max(0.01, flat * Math.hypot(heading.x, heading.z));

  // The mouth cannot reach a pellet under the body, so swim clear of it first.
  if (distance < reach - 1) {
    return {
      direction: { x: heading.x, y: 0, z: heading.z },
      speed: 6,
      isLeaving: true,
    };
  }
  return {
    direction: toPellet,
    speed: (3 + 1.2 * (distance - reach + 1)) * (facing > 0.7 ? 1 : 0.4),
    isLeaving: false,
  };
};

// Moves one living fish
// Input: fish, living (fish array), tank, seconds, night, random
// Output: none
const moveFish = (fish, living, tank, seconds, night, random) => {
  const { maxSpeed } = SPECIES[fish.species];
  const food = senseFood(fish, tank.pellets);
  const course = wander(fish, seconds, night, random);
  const crowd = avoidNeighbours(fish, living);
  const glass = avoidGlass(fish);
  let forces = [glass, crowd, joinSchool(fish, living), course];
  let wanted = maxSpeed * CRUISE_SHARE * (1 - (1 - NIGHT_SPEED) * night);
  let speed;
  let heading;

  if (food) {
    const { direction, speed: near, isLeaving } = approachFood(fish, food);

    // Pellets lie within reach, so the glass only matters when leaving one.
    forces = [isLeaving ? { ...glass, y: 0 } : NOWHERE, crowd, direction];
    wanted = Math.min(maxSpeed * CHASE_SHARE, near) * (1 - 0.3 * night);
  }

  wanted *= vigor(fish) * fish.pace;
  heading = turn(fish, combine(forces), food ? 1 : CRUISE_AGILITY, seconds);
  speed = swimSpeed(fish, wanted, seconds);
  if (!food && size(glass) > 0.2) {
    fish.wander = Math.atan2(heading.z / 0.4, heading.x);
  }
  fish.velocity = add(NOWHERE, heading, speed);
  fish.position = keepInside(
    add(fish.position, fish.velocity, seconds),
    fish.length * BODY_GAP
  );
};

// Floats a dead fish to the surface
// Input: fish, seconds
// Output: none
const floatBody = (fish, seconds) => {
  fish.deadSeconds += seconds;
  fish.thrust = 0;
  fish.position.y = Math.min(
    TANK.height - 1,
    fish.position.y + FLOAT_SPEED * seconds
  );
};

// Moves every fish
// Input: tank, seconds, night (0 to 1), random
// Output: none
export const stepMotion = (tank, seconds, night, random) => {
  const living = tank.fish.filter((fish) => fish.deadSeconds === null);

  for (const fish of tank.fish) {
    if (fish.deadSeconds === null) {
      moveFish(fish, living, tank, seconds, night, random);
    } else {
      floatBody(fish, seconds);
    }
  }
  tank.fish = tank.fish.filter(
    (fish) =>
      fish.deadSeconds === null || fish.deadSeconds < BODY_REMOVED_SECONDS
  );
};
