import * as THREE from 'three';
import { TANK } from '../sim/species.js';
import { between } from '../sim/tank.js';
import { addCaustics, WATER_PERIOD, waterUniforms } from './water.js';

const PLANTS = 40;
const BUBBLES = 36;
const BUBBLE_SPEED = 13;
const HAZE_NEAR = 115;
const HAZE_FAR = 260;
const DAY = { haze: new THREE.Color(0x1d7f95), glow: new THREE.Color(0x8fe3e6) };
const NIGHT = {
  haze: new THREE.Color(0x04131f),
  glow: new THREE.Color(0x12344f),
};

const BACKDROP_VERTEX = `
varying vec3 vPlace;
void main() {
  vPlace = position;
  gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
}
`;
const BACKDROP_FRAGMENT = `
uniform vec3 uHaze;
uniform vec3 uGlow;
varying vec3 vPlace;
void main() {
  float up = smoothstep(-55.0, 65.0, vPlace.y);
  float centre = 1.0 - 0.45 * smoothstep(0.0, 110.0, abs(vPlace.x));
  gl_FragColor = vec4(mix(uHaze, uGlow, up * up * 0.75 * centre), 1.0);
  #include <colorspace_fragment>
}
`;
const SHAFT_FRAGMENT = `
uniform float uTime;
uniform float uDaylight;
varying vec3 vPlace;
void main() {
  float x = vPlace.x + vPlace.y * 0.32;
  float rays = sin(x * 0.11 + uTime * 0.07) * sin(x * 0.23 - uTime * 0.11)
    + 0.5 * sin(x * 0.53 + uTime * 0.17);
  float fade = smoothstep(-38.0, 42.0, vPlace.y);
  float light = smoothstep(0.15, 1.3, rays) * fade * fade * 0.3 * uDaylight;
  gl_FragColor = vec4(vec3(0.75, 0.95, 0.9) * light, 1.0);
}
`;
const BUBBLE_VERTEX = `
varying vec3 vFacing;
void main() {
  vFacing = normalize(normalMatrix * normal);
  gl_Position = projectionMatrix * modelViewMatrix * instanceMatrix
    * vec4(position, 1.0);
}
`;
const BUBBLE_FRAGMENT = `
uniform float uDaylight;
varying vec3 vFacing;
void main() {
  float rim = pow(1.0 - abs(vFacing.z), 1.8);
  float spark = smoothstep(0.9, 0.98, dot(vFacing, normalize(vec3(-0.4, 0.6, 0.7))));
  gl_FragColor = vec4(vec3(0.8, 0.95, 1.0),
    (rim * 0.65 + spark + 0.05) * (0.25 + 0.75 * uDaylight));
}
`;
const SWAY_HEAD = `
uniform float uTime;
attribute vec3 aLean;
`;
const SWAY_BODY = `
float reach = uv.y * uv.y;
transformed.x += reach * (aLean.x + 0.07 * sin(uTime * 0.8 + aLean.z));
transformed.z += reach * (aLean.y + 0.05 * sin(uTime * 0.6 + aLean.z * 1.7));
transformed.y -= reach * 0.35 * dot(aLean.xy, aLean.xy);
`;

// Gives the height of the sand
// Input: x, z in cm
// Output: height in cm, never above 0 inside the tank
const sandHeight = (x, z) =>
  -0.8 +
  0.5 * Math.sin(x * 0.07 + 1) * Math.cos(z * 0.09) +
  0.2 * Math.sin(x * 0.21 + z * 0.13) +
  Math.max(0, -z - TANK.halfDepth) * 0.12;

// Paints grains of sand
// Input: none
// Output: CanvasTexture
const paintSand = () => {
  const size = 512;
  const canvas = document.createElement('canvas');
  let context;
  let image;
  let texture;

  canvas.width = size;
  canvas.height = size;
  context = canvas.getContext('2d');
  image = context.createImageData(size, size);
  for (let i = 0; i < image.data.length; i += 4) {
    const grain = Math.random();
    const light = 0.78 + 0.22 * Math.random() - (grain > 0.96 ? 0.4 : 0);

    image.data[i] = 226 * light;
    image.data[i + 1] = 201 * light;
    image.data[i + 2] = 158 * light;
    image.data[i + 3] = 255;
  }
  context.putImageData(image, 0, 0);
  texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  texture.wrapS = THREE.RepeatWrapping;
  texture.wrapT = THREE.RepeatWrapping;
  texture.repeat.set(12, 5);
  texture.anisotropy = 8;
  return texture;
};

// Builds the sand
// Input: none
// Output: Mesh
const createSand = () => {
  const geometry = new THREE.PlaneGeometry(360, 150, 130, 60);
  const { position } = geometry.attributes;

  geometry.rotateX(-Math.PI / 2);
  geometry.translate(0, 0, -40);
  for (let i = 0; i < position.count; i += 1) {
    position.setY(i, sandHeight(position.getX(i), position.getZ(i)));
  }
  geometry.computeVertexNormals();
  return new THREE.Mesh(
    geometry,
    addCaustics(
      new THREE.MeshStandardMaterial({ map: paintSand(), roughness: 1 }),
      '1.3'
    )
  );
};

// Builds one leaf of height 1, tapered at both ends
// Input: none
// Output: BufferGeometry
const createLeaf = () => {
  const geometry = new THREE.PlaneGeometry(1, 1, 2, 12);
  const { position, uv } = geometry.attributes;
  const shades = [];

  geometry.translate(0, 0.5, 0);
  for (let i = 0; i < position.count; i += 1) {
    const up = uv.getY(i);
    const width = Math.min(1, 0.35 + up * 2) * Math.sqrt(1 - up ** 3);
    // Darker toward the root, with a pale rib along the middle
    const shade = (0.35 + 0.75 * up) * (uv.getX(i) === 0.5 ? 1.25 : 0.85);

    shades.push(shade, shade, shade);
    position.setX(i, position.getX(i) * width);
    position.setZ(i, Math.abs(uv.getX(i) - 0.5) * 0.02 * width);
  }
  geometry.setAttribute('color', new THREE.Float32BufferAttribute(shades, 3));
  geometry.computeVertexNormals();
  return geometry;
};

// Makes leaves lean and sway
// Input: none
// Output: material
const createLeafMaterial = () => {
  const material = new THREE.MeshStandardMaterial({
    roughness: 0.65,
    side: THREE.DoubleSide,
    vertexColors: true,
  });

  material.onBeforeCompile = (shader) => {
    Object.assign(shader.uniforms, waterUniforms);
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', `#include <common>\n${SWAY_HEAD}`)
      .replace(
        '#include <begin_vertex>',
        `#include <begin_vertex>\n${SWAY_BODY}`
      );
  };
  material.customProgramCacheKey = () => 'leaf';
  // Leaves need uv for the sway although they have no texture.
  material.defines = { ...material.defines, USE_UV: '' };
  return addCaustics(material, '0.7');
};

// Chooses where a plant stands: mostly at the back, fewer at the sides
// Input: index
// Output: { x, z, wide, height }
const placePlant = (index) => {
  const front = index % 8 === 0;
  const wide = index % 3 === 0;
  const side = index % 2 === 0 ? 1 : -1;
  const x = side * TANK.halfWidth * (1.15 - 1.05 * Math.random() ** 1.7);

  if (front) {
    return { x: side * between(Math.random, 38, 54), z: 8, wide, height: 9 };
  }
  return {
    x,
    z: between(Math.random, -38, -13),
    wide,
    height: wide
      ? between(Math.random, 12, 20)
      : between(Math.random, 24, 50) * (0.55 + 0.45 * Math.abs(x / 54)),
  };
};

// Builds all plants, drawn in one call
// Input: none
// Output: InstancedMesh
const createPlants = () => {
  const leavesOf = ({ wide }) => (wide ? 13 : 15);
  const places = Array.from({ length: PLANTS }, (_, i) => placePlant(i));
  const total = places.reduce((sum, place) => sum + leavesOf(place), 0);
  const geometry = createLeaf();
  const plants = new THREE.InstancedMesh(
    geometry,
    createLeafMaterial(),
    total
  );
  const leans = new Float32Array(total * 3);
  const holder = new THREE.Object3D();
  const colour = new THREE.Color();
  let index = 0;

  for (const place of places) {
    const { x, z, wide, height } = place;
    const hue = between(Math.random, 0.24, 0.36);

    for (let i = 0; i < leavesOf(place); i += 1) {
      const lean = wide
        ? between(Math.random, 0.25, 0.75)
        : between(Math.random, 0.05, 0.5);

      holder.position.set(
        x + between(Math.random, -1.5, 1.5),
        sandHeight(x, z) - 0.5,
        z + between(Math.random, -1.5, 1.5)
      );
      holder.rotation.y = between(Math.random, 0, 2 * Math.PI);
      holder.scale.set(
        wide ? between(Math.random, 2, 3.2) : between(Math.random, 0.7, 1.3),
        height * between(Math.random, 0.65, 1),
        wide ? height : height * 0.6
      );
      holder.updateMatrix();
      plants.setMatrixAt(index, holder.matrix);
      plants.setColorAt(
        index,
        colour.setHSL(hue, 0.6, between(Math.random, 0.2, 0.4))
      );
      // The sway is along the leaf's own axes; z holds the phase.
      leans.set([0, lean, x * 0.12 + Math.random()], index * 3);
      index += 1;
    }
  }
  geometry.setAttribute('aLean', new THREE.InstancedBufferAttribute(leans, 3));
  plants.frustumCulled = false;
  return plants;
};

// Builds the bubbles: two streams that wobble upward
// Input: none
// Output: { mesh, update(seconds) }
const createBubbles = () => {
  const mesh = new THREE.InstancedMesh(
    new THREE.SphereGeometry(1, 14, 10),
    new THREE.ShaderMaterial({
      uniforms: waterUniforms,
      vertexShader: BUBBLE_VERTEX,
      fragmentShader: BUBBLE_FRAGMENT,
      transparent: true,
      depthWrite: false,
    }),
    BUBBLES
  );
  const holder = new THREE.Object3D();
  const bubbles = Array.from({ length: BUBBLES }, (_, i) => ({
    x: i % 3 === 0 ? 31 : -36,
    z: i % 3 === 0 ? -14 : -9,
    start: between(Math.random, 0, 90),
    size: between(Math.random, 0.18, 0.55),
    phase: between(Math.random, 0, 6),
  }));

  mesh.frustumCulled = false;
  return {
    mesh,
    update: (seconds) => {
      bubbles.forEach(({ x, z, start, size, phase }, i) => {
        // The path is longer than the tank, which leaves pauses in the stream.
        const y = (start + seconds * BUBBLE_SPEED * (0.8 + size * 0.5)) % 90;
        const sway = Math.sin(seconds * 3 + phase + y * 0.1);

        holder.position.set(x + sway * (0.4 + y * 0.02), y, z + sway * 0.3);
        holder.scale.setScalar(y > TANK.height ? 0 : size * (1 + y / 150));
        holder.updateMatrix();
        mesh.setMatrixAt(i, holder.matrix);
      });
      mesh.instanceMatrix.needsUpdate = true;
    },
  };
};

// Builds a large plane with its own shader
// Input: fragmentShader, uniforms, z, extra material options
// Output: Mesh
const createCurtain = (fragmentShader, uniforms, z, options) => {
  const curtain = new THREE.Mesh(
    new THREE.PlaneGeometry(320, 140),
    new THREE.ShaderMaterial({
      uniforms,
      vertexShader: BACKDROP_VERTEX,
      fragmentShader,
      depthWrite: false,
      ...options,
    })
  );

  curtain.position.set(0, 30, z);
  return curtain;
};

// Adds everything around the fish to the scene
// Input: scene
// Output: { update(seconds, night) }
export const createEnvironment = (scene) => {
  const sun = new THREE.DirectionalLight(0xfff4e0, 1);
  const ambient = new THREE.HemisphereLight(0xc4eef5, 0x8a7a58, 1);
  const colours = {
    uHaze: { value: new THREE.Color() },
    uGlow: { value: new THREE.Color() },
  };
  const backdrop = createCurtain(BACKDROP_FRAGMENT, colours, -110, {});
  const shafts = createCurtain(SHAFT_FRAGMENT, waterUniforms, -6, {
    transparent: true,
    blending: THREE.AdditiveBlending,
  });
  const bubbles = createBubbles();

  scene.fog = new THREE.Fog(0x000000, HAZE_NEAR, HAZE_FAR);
  backdrop.renderOrder = -1;
  sun.position.set(20, 90, 50);
  scene.add(sun, ambient, backdrop, shafts);
  scene.add(createSand(), createPlants(), bubbles.mesh);

  return {
    update: (seconds, night) => {
      waterUniforms.uTime.value = seconds % WATER_PERIOD;
      waterUniforms.uDaylight.value = 1 - night;
      colours.uHaze.value.lerpColors(DAY.haze, NIGHT.haze, night);
      colours.uGlow.value.lerpColors(DAY.glow, NIGHT.glow, night);
      scene.fog.color.copy(colours.uHaze.value);
      sun.intensity = 2.8 - 2.35 * night;
      ambient.intensity = 1.9 - 1.45 * night;
      bubbles.update(seconds);
    },
  };
};
