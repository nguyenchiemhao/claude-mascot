import * as THREE from 'three';
import { createEnvironment } from './environment.js';
import { createFishModel, updateFishModel } from './fish-model.js';

const FIELD_OF_VIEW = 26;
// The view shows the whole height, so floating food and fish stay visible.
const VIEW_BOTTOM = -3;
const VIEW_HEIGHT = 66;
const MAX_VIEW_WIDTH = 160;
const MAX_PIXEL_RATIO = 1;
const MAX_PELLETS = 60;

// Builds the food pellets, drawn in one call
// Input: none
// Output: InstancedMesh
const createPellets = () => {
  const pellets = new THREE.InstancedMesh(
    new THREE.IcosahedronGeometry(0.32, 1),
    new THREE.MeshStandardMaterial({ color: 0x9a5a2a, roughness: 0.9 }),
    MAX_PELLETS
  );

  pellets.count = 0;
  pellets.frustumCulled = false;
  return pellets;
};

// Builds the whole scene
// Input: canvas
// Output: { render(tank, seconds, night), resize(), pointToTankX(u, v) }
export const createScene = (canvas) => {
  const renderer = new THREE.WebGLRenderer({
    canvas,
    antialias: true,
    powerPreference: 'low-power',
  });
  const scene = new THREE.Scene();
  const camera = new THREE.PerspectiveCamera(FIELD_OF_VIEW, 1, 10, 500);
  const environment = createEnvironment(scene);
  const pellets = createPellets();
  const matrix = new THREE.Matrix4();
  const models = new Map();
  let visibleWidth = MAX_VIEW_WIDTH;

  // Fits the camera to the canvas
  // Input: none
  // Output: none
  const resize = () => {
    const width = canvas.clientWidth || 1;
    const height = canvas.clientHeight || 1;
    const aspect = width / height;
    const visibleHeight = Math.min(VIEW_HEIGHT, MAX_VIEW_WIDTH / aspect);
    const centre = VIEW_BOTTOM + visibleHeight / 2;
    const half = THREE.MathUtils.degToRad(FIELD_OF_VIEW / 2);

    visibleWidth = visibleHeight * aspect;
    renderer.setPixelRatio(Math.min(devicePixelRatio, MAX_PIXEL_RATIO));
    renderer.setSize(width, height, false);
    camera.aspect = aspect;
    camera.position.set(0, centre + 5, visibleHeight / 2 / Math.tan(half));
    camera.lookAt(0, centre, 0);
    camera.updateProjectionMatrix();
  };

  // Turns a point on the screen into a place along the tank
  // Input: u, v (0 to 1 from the top left; v does not matter)
  // Output: x in cm
  const pointToTankX = (u) => (u - 0.5) * visibleWidth;

  // Adds, updates and removes fish models to match the tank
  // Input: fish array
  // Output: none
  const syncFish = (fish) => {
    const ids = new Set(fish.map(({ id }) => id));

    for (const [id, model] of models) {
      if (ids.has(id)) continue;
      scene.remove(model);
      model.userData.dispose();
      models.delete(id);
    }
    for (const one of fish) {
      if (!models.has(one.id)) {
        models.set(one.id, createFishModel(one.species));
        scene.add(models.get(one.id));
      }
      updateFishModel(models.get(one.id), one);
    }
  };

  // Places the pellets
  // Input: pellet array
  // Output: none
  const syncPellets = (list) => {
    list.forEach(({ x, y, z }, i) => {
      pellets.setMatrixAt(i, matrix.makeTranslation(x, y, z));
    });
    pellets.count = list.length;
    pellets.instanceMatrix.needsUpdate = true;
  };

  // Draws one frame
  // Input: tank, seconds, night (0 to 1)
  // Output: none
  const render = (tank, seconds, night) => {
    syncFish(tank.fish);
    syncPellets(tank.pellets);
    environment.update(seconds, night);
    renderer.render(scene, camera);
  };

  scene.add(pellets);
  resize();
  return { render, resize, pointToTankX };
};
