import { dropFood, stepFood } from './sim/food.js';
import { advanceLife, catchUp } from './sim/life.js';
import { nightLevel, stepMotion } from './sim/motion.js';
import { loadTank, openStorage, saveTank } from './storage.js';
import { createScene } from './view/scene.js';

const MAX_STEP_SECONDS = 1 / 30;
const FRAME_MS = 1000 / 30;
const GAP_SECONDS = 5;
const SAVE_MS = 10000;

const canvas = document.querySelector('#tank');
const debug = new URLSearchParams(location.search).has('debug');
const state = { tank: null, night: null, covered: false };
const storage = openStorage(() => localStorage);

let view;
let lastTime;
let lastFrame = 0;
let canSave = false;

// Gives how dark it is now
// Input: none
// Output: number from 0 to 1; a debug value wins
const currentNight = () => {
  const now = new Date();

  if (state.night !== null) return state.night;
  return nightLevel(now.getHours() + now.getMinutes() / 60);
};

// Moves the simulation to the present
// Input: night (0 to 1)
// Output: none
const advance = (night) => {
  const now = Date.now();
  const seconds = Math.max(0, (now - lastTime) / 1000);
  const steps = Math.ceil(seconds / MAX_STEP_SECONDS - 0.2);

  lastTime = now;
  if (seconds > GAP_SECONDS) {
    catchUp(state.tank, seconds, Math.random);
    return;
  }
  for (let i = 0; i < steps; i += 1) {
    stepFood(state.tank, seconds / steps, Math.random);
    stepMotion(state.tank, seconds / steps, night, Math.random);
  }
  advanceLife(state.tank, seconds / 3600, Math.random);
};

// Draws one frame, at most 30 per second
// Input: time (ms from requestAnimationFrame)
// Output: none
const drawFrame = (time) => {
  const night = currentNight();

  requestAnimationFrame(drawFrame);
  if (time - lastFrame < FRAME_MS - 4) return;
  lastFrame = time;
  advance(night);
  // The tank lives on behind a maximized window, but nobody sees it.
  if (!state.covered) view.render(state.tank, time / 1000, night);
};

// Saves the tank as of its last simulated moment
// Input: none
// Output: none
const save = () => canSave && saveTank(storage, state.tank, lastTime);

// Drops food where the user clicked
// Input: u, v (0 to 1 from the top left corner)
// Output: none
const feedAt = (u, v) => {
  if (!Number.isFinite(u) || !Number.isFinite(v)) return;
  dropFood(state.tank, view.pointToTankX(u, v), Math.random);
};

// Handles a message from the wallpaper app
// Input: event with data { type: 'feed', x, y } or { type: 'covered', value }
// Output: none
const handleHostMessage = ({ data }) => {
  if (data?.type === 'feed') feedAt(data.x, data.y);
  if (data?.type === 'covered') state.covered = data.value === true;
};

// Connects clicks, host messages, resizing and saving
// Input: none
// Output: none
const listen = () => {
  canvas.addEventListener('pointerdown', (event) => {
    if (event.button !== 0) return;
    feedAt(event.clientX / innerWidth, event.clientY / innerHeight);
  });
  window.chrome?.webview?.addEventListener('message', handleHostMessage);
  window.addEventListener('resize', () => view.resize());
  window.addEventListener('pagehide', save);
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) save();
  });
  setInterval(save, SAVE_MS);
};

// Starts the tank
// Input: none
// Output: none
const start = () => {
  const now = Date.now();
  let loaded;

  try {
    view = createScene(canvas);
  } catch (error) {
    console.error('Could not start WebGL', error);
    document.querySelector('#message').hidden = false;
    return;
  }
  loaded = loadTank(storage, now, Math.random);
  state.tank = loaded.tank;
  canSave = loaded.canSave;
  lastTime = now;
  catchUp(state.tank, loaded.gapSeconds, Math.random);
  if (debug) window.fishDesk = state;
  listen();
  requestAnimationFrame(drawFrame);
};

start();
