// Tank size in centimetres: x and z are centred, y runs from sand to surface.
export const TANK = {
  halfWidth: 53.5,
  height: 60,
  halfDepth: 20,
  maxFish: 20,
};

// Lengths in cm, speeds in cm/s, depthRange as a share of the tank height.
export const SPECIES = {
  tetra: {
    adultLength: 6,
    schooling: true,
    maxSpeed: 30,
    lifespanDays: 30,
    limit: 12,
    start: 8,
    depthRange: [0.45, 0.7],
  },
  platy: {
    adultLength: 9,
    schooling: false,
    maxSpeed: 24,
    lifespanDays: 30,
    limit: 5,
    start: 3,
    depthRange: [0.2, 0.6],
  },
  angelfish: {
    adultLength: 16,
    schooling: false,
    maxSpeed: 18,
    lifespanDays: 60,
    limit: 3,
    start: 2,
    depthRange: [0.35, 0.65],
  },
};
