import * as THREE from 'three';

const WIDTH = 512;
const HEIGHT = 256;

const FIN_COLOURS = {
  tetra: ['rgba(214, 222, 214, 0.55)', 'rgba(255, 255, 255, 0.5)'],
  platy: ['rgba(250, 120, 30, 0.85)', 'rgba(120, 30, 0, 0.45)'],
  angelfish: ['rgba(205, 208, 200, 0.8)', 'rgba(50, 50, 50, 0.45)'],
};

// Creates a canvas with its drawing context
// Input: width, height
// Output: 2D context
const createContext = (width, height) => {
  const canvas = document.createElement('canvas');

  canvas.width = width;
  canvas.height = height;
  return canvas.getContext('2d');
};

// Turns a canvas into a colour texture
// Input: 2D context
// Output: CanvasTexture
const toTexture = ({ canvas }) => {
  const texture = new THREE.CanvasTexture(canvas);

  texture.colorSpace = THREE.SRGBColorSpace;
  texture.anisotropy = 4;
  return texture;
};

// Fills the canvas with colours from back to belly
// Input: context, stops (array of [position, colour])
// Output: none
const fillShade = (context, stops) => {
  const shade = context.createLinearGradient(0, 0, 0, HEIGHT);

  stops.forEach(([at, colour]) => shade.addColorStop(at, colour));
  context.fillStyle = shade;
  context.fillRect(0, 0, WIDTH, HEIGHT);
};

// Draws a soft-edged band
// Input: context, points (array of [x, y] as shares), colour, width in px
// Output: none
const drawBand = (context, points, colour, width) => {
  context.save();
  context.strokeStyle = colour;
  context.lineWidth = width;
  context.lineCap = 'round';
  context.lineJoin = 'round';
  context.shadowColor = colour;
  context.shadowBlur = width * 0.35;
  context.beginPath();
  points.forEach(([x, y]) => context.lineTo(x * WIDTH, y * HEIGHT));
  context.stroke();
  context.restore();
};

const PAINTERS = {
  // Olive back, neon stripe, red rear, silver belly
  tetra: (context) => {
    fillShade(context, [
      [0, '#4d5a3a'],
      [0.3, '#6f7d55'],
      [0.5, '#c9d4cf'],
      [1, '#f2f4ee'],
    ]);
    drawBand(context, [[0.42, 0.74], [0.6, 0.7], [0.82, 0.62]], '#e0202c', 58);
    drawBand(context, [[0.08, 0.42], [0.3, 0.38], [0.72, 0.42]], '#0fa8ff', 44);
    drawBand(context, [[0.1, 0.4], [0.3, 0.36], [0.66, 0.4]], '#9ff6ff', 12);
  },
  // Bright orange with a darker back and tail
  platy: (context) => {
    fillShade(context, [
      [0, '#c8460c'],
      [0.35, '#fb7a18'],
      [0.75, '#ffa53a'],
      [1, '#ffd79a'],
    ]);
    drawBand(context, [[0.76, 0.2], [0.76, 0.8]], 'rgba(60, 14, 4, 0.75)', 24);
  },
  // Silver with black bars and a golden brow
  angelfish: (context) => {
    fillShade(context, [
      [0, '#a89c62'],
      [0.25, '#d9d8c8'],
      [0.6, '#eef1ee'],
      [1, '#dfe3e0'],
    ]);
    drawBand(context, [[0.13, 0], [0.105, 1]], 'rgba(20, 20, 22, 0.85)', 17);
    drawBand(context, [[0.38, 0], [0.36, 1]], 'rgba(18, 18, 20, 0.92)', 30);
    drawBand(context, [[0.61, 0], [0.61, 1]], 'rgba(18, 18, 20, 0.92)', 34);
    drawBand(context, [[0.76, 0], [0.76, 1]], 'rgba(20, 20, 22, 0.8)', 14);
  },
};

// Adds faint rows of scales
// Input: context
// Output: none
const drawScales = (context) => {
  context.lineWidth = 1.2;
  for (let row = 0; row < 18; row += 1) {
    for (let column = 0; column < 34; column += 1) {
      const x = 90 + column * 10 + (row % 2) * 5;
      const y = row * 15;

      context.strokeStyle = 'rgba(0, 0, 0, 0.13)';
      context.beginPath();
      context.arc(x, y, 8, -Math.PI / 2, Math.PI / 2);
      context.stroke();
      context.strokeStyle = 'rgba(255, 255, 255, 0.12)';
      context.beginPath();
      context.arc(x - 1.5, y, 8, -Math.PI / 2, Math.PI / 2);
      context.stroke();
    }
  }
};

// Draws the iris, the gill cover and the mouth
// Input: context, shape (with eye and body rows)
// Output: none
const drawHead = (context, { eye: [along, height, radius], body }) => {
  const after = body.findIndex(([distance]) => distance >= along);
  const [near, far] = [body[after - 1], body[after]];
  const share = (along - near[0]) / (far[0] - near[0]);
  const top = near[1] + (far[1] - near[1]) * share;
  const bottom = near[2] + (far[2] - near[2]) * share;
  const y = ((top - height) / (top - bottom)) * HEIGHT;
  const tall = (radius / (top - bottom)) * HEIGHT;

  context.fillStyle = '#e9d9a0';
  context.beginPath();
  context.ellipse(along * WIDTH, y, radius * WIDTH * 1.6, tall * 1.6, 0, 0, 7);
  context.fill();
  context.strokeStyle = 'rgba(40, 20, 10, 0.35)';
  context.lineWidth = 3;
  context.beginPath();
  context.ellipse(0.17 * WIDTH, HEIGHT * 0.55, 22, 70, 0, -1.3, 1.3);
  context.stroke();
};

// Paints the skin of a species
// Input: speciesId, shape (body rows and eye)
// Output: CanvasTexture
export const paintBody = (speciesId, shape) => {
  const context = createContext(WIDTH, HEIGHT);

  PAINTERS[speciesId](context);
  drawScales(context);
  drawHead(context, shape);
  return toTexture(context);
};

// Paints a fin with rays; the top of the canvas is the outer edge
// Input: speciesId
// Output: CanvasTexture
export const paintFin = (speciesId) => {
  const [web, ray] = FIN_COLOURS[speciesId];
  const context = createContext(256, 64);
  const fade = context.createLinearGradient(0, 0, 0, 64);

  context.fillStyle = web;
  context.fillRect(0, 0, 256, 64);
  context.strokeStyle = ray;
  for (let x = 6; x < 256; x += 12) {
    context.beginPath();
    context.moveTo(x, 64);
    context.lineTo(x, 0);
    context.stroke();
  }
  fade.addColorStop(0, 'rgba(0, 0, 0, 0.45)');
  fade.addColorStop(0.5, 'rgba(0, 0, 0, 0)');
  context.globalCompositeOperation = 'destination-out';
  context.fillStyle = fade;
  context.fillRect(0, 0, 256, 64);
  return toTexture(context);
};
