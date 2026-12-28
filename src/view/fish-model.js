import * as THREE from 'three';
import { vigor } from '../sim/life.js';
import { headingOf } from '../sim/tank.js';
import { paintBody, paintFin } from './fish-paint.js';
import { addCaustics } from './water.js';

const RING_STEPS = 20;
const BODY_STEPS = 32;
const FIN_ACROSS = 10;
const FIN_OUT = 5;
const FADE_SECONDS = 300;

// Shapes are for a fish of length 1 facing +x, with the nose at x 0.5.
// body rows: [distance from the nose, top, bottom, half width]
// fins: base from front to back, tip as a curve through three points
const SHAPES = {
  tetra: {
    body: [
      [0, 0.005, -0.005, 0.002],
      [0.05, 0.045, -0.04, 0.03],
      [0.16, 0.09, -0.09, 0.05],
      [0.32, 0.115, -0.125, 0.056],
      [0.5, 0.095, -0.1, 0.046],
      [0.66, 0.055, -0.055, 0.026],
      [0.78, 0.036, -0.036, 0.01],
    ],
    eye: [0.1, 0.018, 0.021],
    fins: [
      { base: [[-0.26, 0.034], [-0.26, -0.034]], tip: [[-0.5, 0.13], [-0.36, 0], [-0.5, -0.13]] },
      { base: [[0.1, 0.108], [-0.02, 0.095]], tip: [[0.03, 0.23], [-0.05, 0.19], [-0.1, 0.13]] },
      { base: [[-0.01, -0.095], [-0.2, -0.045]], tip: [[-0.07, -0.18], [-0.14, -0.13], [-0.24, -0.09]] },
    ],
    pectoral: [0.22, -0.045, 0.1],
  },
  platy: {
    body: [
      [0, 0.01, -0.01, 0.004],
      [0.05, 0.05, -0.05, 0.035],
      [0.16, 0.115, -0.115, 0.068],
      [0.34, 0.165, -0.165, 0.082],
      [0.52, 0.135, -0.125, 0.062],
      [0.68, 0.088, -0.08, 0.036],
      [0.78, 0.072, -0.068, 0.016],
    ],
    eye: [0.1, 0.03, 0.021],
    fins: [
      { base: [[-0.26, 0.07], [-0.26, -0.066]], tip: [[-0.47, 0.13], [-0.55, 0], [-0.47, -0.13]] },
      { base: [[0.08, 0.158], [-0.12, 0.11]], tip: [[0.02, 0.27], [-0.1, 0.27], [-0.2, 0.18]] },
      { base: [[-0.03, -0.13], [-0.14, -0.095]], tip: [[-0.08, -0.23], [-0.14, -0.21], [-0.19, -0.14]] },
    ],
    pectoral: [0.26, -0.04, 0.13],
  },
  angelfish: {
    body: [
      [0, 0.01, -0.01, 0.004],
      [0.05, 0.06, -0.045, 0.026],
      [0.17, 0.18, -0.16, 0.046],
      [0.36, 0.27, -0.27, 0.056],
      [0.54, 0.21, -0.21, 0.042],
      [0.68, 0.09, -0.09, 0.024],
      [0.77, 0.055, -0.055, 0.01],
    ],
    eye: [0.115, 0.04, 0.022],
    fins: [
      { base: [[-0.25, 0.052], [-0.25, -0.052]], tip: [[-0.52, 0.16], [-0.42, 0], [-0.52, -0.16]] },
      { base: [[0.12, 0.262], [-0.18, 0.09]], tip: [[-0.2, 0.62], [-0.2, 0.36], [-0.27, 0.16]] },
      { base: [[0.1, -0.262], [-0.18, -0.09]], tip: [[-0.22, -0.64], [-0.2, -0.36], [-0.27, -0.16]] },
      { base: [[0.2, -0.2], [0.17, -0.22]], tip: [[0.03, -0.56], [0.02, -0.57], [0.01, -0.56]] },
    ],
    pectoral: [0.3, -0.03, 0.12],
  },
};

const BEND_HEAD = `
uniform float uPhase;
uniform float uThrust;
uniform float uBend;
attribute float aFlap;
float along() { return 0.5 - position.x; }
`;

// Tail wave grows toward the tail; a turn curves the tail into the turn.
const BEND_NORMAL = `
float s = along();
float wave = (0.012 + 0.1 * s * s) * (0.3 + 0.7 * uThrust);
float slope = 0.2 * s * (0.3 + 0.7 * uThrust) * sin(uPhase - s * 5.0)
  - wave * 5.0 * cos(uPhase - s * 5.0) + 0.5 * uBend * s;
objectNormal.x += slope * objectNormal.z;
`;
const BEND_POSITION = `
transformed.z += wave * sin(uPhase - s * 5.0) + 0.25 * uBend * s * s;
transformed.z += aFlap * (0.6 + 0.4 * sin(uPhase * 0.5 + s * 3.0));
`;

const parts = new Map();

// Makes a material bend with the swimming fish
// Input: material, uniforms
// Output: the same material
const makeFlexible = (material, uniforms) => {
  material.onBeforeCompile = (shader) => {
    Object.assign(shader.uniforms, uniforms);
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', `#include <common>\n${BEND_HEAD}`)
      .replace(
        '#include <beginnormal_vertex>',
        `#include <beginnormal_vertex>\n${BEND_NORMAL}`
      )
      .replace(
        '#include <begin_vertex>',
        `#include <begin_vertex>\n${BEND_POSITION}`
      );
  };
  material.customProgramCacheKey = () => 'fish';
  return addCaustics(material, '0.6');
};

// Builds a grid geometry from a point function
// Input: columns, rows, place(u, v) giving { x, y, z, flap }
// Output: BufferGeometry with uv and aFlap
const buildGrid = (columns, rows, place) => {
  const geometry = new THREE.BufferGeometry();
  const positions = [];
  const uvs = [];
  const flaps = [];
  const indices = [];

  for (let i = 0; i <= columns; i += 1) {
    for (let j = 0; j <= rows; j += 1) {
      const { x, y, z, flap = 0 } = place(i / columns, j / rows);
      const a = i * (rows + 1) + j;

      positions.push(x, y, z);
      uvs.push(i / columns, j / rows);
      flaps.push(flap);
      if (i === columns || j === rows) continue;
      indices.push(a, a + 1, a + rows + 1);
      indices.push(a + 1, a + rows + 2, a + rows + 1);
    }
  }
  geometry.setAttribute(
    'position',
    new THREE.Float32BufferAttribute(positions, 3)
  );
  geometry.setAttribute('uv', new THREE.Float32BufferAttribute(uvs, 2));
  geometry.setAttribute('aFlap', new THREE.Float32BufferAttribute(flaps, 1));
  geometry.setIndex(indices);
  geometry.computeVertexNormals();
  return geometry;
};

// Joins geometries that have the same attributes
// Input: list of BufferGeometry
// Output: BufferGeometry
const join = (list) => {
  const joined = new THREE.BufferGeometry();
  const indices = [];
  let offset = 0;

  for (const geometry of list) {
    const start = offset;

    geometry.index.array.forEach((index) => indices.push(index + start));
    offset += geometry.attributes.position.count;
  }
  for (const name of ['position', 'normal', 'uv', 'aFlap']) {
    const { itemSize } = list[0].attributes[name];
    const values = list.flatMap((g) => Array.from(g.attributes[name].array));

    joined.setAttribute(
      name,
      new THREE.Float32BufferAttribute(values, itemSize)
    );
  }
  joined.setIndex(indices);
  return joined;
};

// Builds the body as a tube of ellipses
// Input: rows of the body shape
// Output: BufferGeometry; uv x runs nose to tail, uv y belly to back
const buildBody = (rows) => {
  const curveOf = (column) =>
    new THREE.SplineCurve(
      rows.map((row) => new THREE.Vector2(row[0], row[column]))
    );
  const [top, bottom, width] = [1, 2, 3].map(curveOf);
  const point = new THREE.Vector2();
  const geometry = buildGrid(BODY_STEPS, RING_STEPS, (u, v) => {
    const angle = v * 2 * Math.PI;
    const high = top.getPoint(u, point).y;
    const along = point.x;
    const low = bottom.getPoint(u, point).y;
    const half = Math.max(0, width.getPoint(u, point).y);

    return {
      x: 0.5 - along,
      y: (high + low) / 2 + ((high - low) / 2) * Math.sin(angle),
      z: half * Math.cos(angle),
    };
  });
  const { position, normal, uv } = geometry.attributes;

  for (let i = 0; i < uv.count; i += 1) {
    const angle = uv.getY(i) * 2 * Math.PI;

    uv.setXY(i, 0.5 - position.getX(i), (Math.sin(angle) + 1) / 2);
  }
  // The first and last points of each ring meet, so share their normal.
  for (let i = 0; i <= BODY_STEPS; i += 1) {
    const a = i * (RING_STEPS + 1);
    const b = a + RING_STEPS;
    const mean = new THREE.Vector3()
      .fromBufferAttribute(normal, a)
      .add(new THREE.Vector3().fromBufferAttribute(normal, b))
      .normalize();

    normal.setXYZ(a, mean.x, mean.y, mean.z);
    normal.setXYZ(b, mean.x, mean.y, mean.z);
  }
  return geometry;
};

// Builds one flat fin in the plane of the body
// Input: fin { base, tip }
// Output: BufferGeometry
const buildFin = ({ base, tip }) => {
  const [from, to] = base.map(([x, y]) => new THREE.Vector2(x, y));
  const edge = new THREE.SplineCurve(
    tip.map(([x, y]) => new THREE.Vector2(x, y))
  );

  return buildGrid(FIN_ACROSS, FIN_OUT, (u, v) => {
    const start = from.clone().lerp(to, u);
    const point = start.lerp(edge.getPoint(u), v);

    return { x: point.x, y: point.y, z: 0 };
  });
};

// Builds one side fin that paddles
// Input: [distance from the nose, height, size], side (1 or -1), body rows
// Output: BufferGeometry
const buildPectoral = ([along, height, length], side, rows) => {
  const row = rows.find(([distance]) => distance >= along);

  return buildGrid(4, 4, (u, v) => ({
    x: 0.5 - along - v * length * (0.9 - 0.25 * u),
    y: height + (0.5 - u) * length * (0.25 + 0.6 * v) - v * length * 0.25,
    z: side * row[3] * 0.85,
    flap: side * v * length * 0.6,
  }));
};

// Builds both eyes
// Input: [distance from the nose, height, radius], body rows
// Output: BufferGeometry
const buildEyes = ([along, height, radius], rows) => {
  const after = rows.findIndex(([distance]) => distance >= along);
  const [near, far] = [rows[after - 1], rows[after]];
  const share = (along - near[0]) / (far[0] - near[0]);
  const half = near[3] + (far[3] - near[3]) * share;

  return join(
    [1, -1].map((side) => {
      const eye = new THREE.SphereGeometry(radius, 12, 8);
      const flaps = new Float32Array(eye.attributes.position.count);

      eye.scale(1, 1, 0.5);
      eye.translate(0.5 - along, height, side * half * 0.92);
      eye.setAttribute('aFlap', new THREE.BufferAttribute(flaps, 1));
      return eye;
    })
  );
};

// Gives the geometry and textures shared by a species
// Input: speciesId
// Output: { body, fins, eyes, bodyMap, finMap }
const partsOf = (speciesId) => {
  const shape = SHAPES[speciesId];

  if (!parts.has(speciesId)) {
    parts.set(speciesId, {
      body: buildBody(shape.body),
      fins: join([
        ...shape.fins.map(buildFin),
        buildPectoral(shape.pectoral, 1, shape.body),
        buildPectoral(shape.pectoral, -1, shape.body),
      ]),
      eyes: buildEyes(shape.eye, shape.body),
      bodyMap: paintBody(speciesId, shape),
      finMap: paintFin(speciesId),
    });
  }
  return parts.get(speciesId);
};

// Creates the model of one fish
// Input: speciesId
// Output: Object3D
export const createFishModel = (speciesId) => {
  const { body, fins, eyes, bodyMap, finMap } = partsOf(speciesId);
  const uniforms = {
    uPhase: { value: 0 },
    uThrust: { value: 0 },
    uBend: { value: 0 },
  };
  const skin = new THREE.MeshStandardMaterial({
    map: bodyMap,
    emissiveMap: bodyMap,
    emissive: 0xffffff,
    emissiveIntensity: speciesId === 'tetra' ? 0.3 : 0.08,
    roughness: 0.38,
    metalness: 0.15,
    transparent: true,
  });
  const web = new THREE.MeshStandardMaterial({
    map: finMap,
    roughness: 0.6,
    side: THREE.DoubleSide,
    transparent: true,
    depthWrite: false,
  });
  const pupil = new THREE.MeshStandardMaterial({
    color: 0x050505,
    roughness: 0.1,
    transparent: true,
  });
  const materials = [skin, web, pupil];
  const model = new THREE.Group();

  materials.forEach((material) => makeFlexible(material, uniforms));
  model.add(
    new THREE.Mesh(body, skin),
    new THREE.Mesh(fins, web),
    new THREE.Mesh(eyes, pupil)
  );
  model.rotation.order = 'YZX';
  model.userData = {
    uniforms,
    materials,
    dispose: () => materials.forEach((material) => material.dispose()),
  };
  return model;
};

// Sets colour from the inherited tone, sex and health
// Input: material, fish
// Output: none
const tint = (material, fish) => {
  const tone = (fish.hue - 1) * 1.5;
  const strength = fish.sex === 'm' ? 1 : 0.86;
  const pale = 1 - vigor(fish);

  material.color
    .setRGB(1 + tone, 1, 1 - tone)
    .multiplyScalar(strength)
    .lerp(new THREE.Color(0.75, 0.78, 0.75), pale);
};

// Moves and colours the model to match its fish
// Input: model, fish
// Output: none
export const updateFishModel = (model, fish) => {
  const { uniforms, materials } = model.userData;
  const { x, y, z } = headingOf(fish);
  const dead = fish.deadSeconds !== null;
  const opacity = dead ? Math.max(0, 1 - fish.deadSeconds / FADE_SECONDS) : 1;
  const roll = dead ? Math.min(1, fish.deadSeconds / 6) * Math.PI : 0;
  const plump = 0.65 + 0.35 * vigor(fish);

  uniforms.uPhase.value = fish.beatPhase;
  uniforms.uThrust.value = fish.thrust;
  uniforms.uBend.value = dead ? 0 : fish.bend;
  model.position.copy(fish.position);
  model.rotation.set(roll, -Math.atan2(z, x), dead ? 0 : Math.asin(y));
  model.scale.set(1, 0.85 + 0.15 * vigor(fish), plump);
  model.scale.multiplyScalar(fish.length);
  materials.forEach((material) => (material.opacity = opacity));
  tint(materials[0], fish);
  tint(materials[1], fish);
};
