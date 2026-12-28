// Seconds after which every water motion is back at its start. All speeds are
// multiples of 0.00125, so shader time can restart there without a jump.
// Without a restart, 32-bit shader time makes motion jerky after a few days.
export const WATER_PERIOD = (2 * Math.PI) / 0.00125;

// Uniforms shared by everything that is lit through the moving water surface
export const waterUniforms = {
  uTime: { value: 0 },
  uDaylight: { value: 1 },
};

const VERTEX_HEAD = 'varying vec3 vWaterPosition;';
const VERTEX_BODY = `
vec4 waterPosition = vec4(transformed, 1.0);
#ifdef USE_INSTANCING
  waterPosition = instanceMatrix * waterPosition;
#endif
vWaterPosition = (modelMatrix * waterPosition).xyz;
`;
const FRAGMENT_HEAD = `
uniform float uTime;
uniform float uDaylight;
varying vec3 vWaterPosition;

// Bright moving net of light, from 0 to about 1
float caustics(vec3 at) {
  vec2 p = mod((at.xz + vec2(at.y * 0.4, 0.0)) / 30.0 * 6.2832, 6.2832) - 250.0;
  vec2 q = p;
  float sum = 1.0;
  for (int n = 1; n <= 4; n++) {
    float t = uTime * 0.45 * (1.0 - 3.5 / float(n));
    q = p + vec2(cos(t - q.x) + sin(t + q.y), sin(t - q.y) + cos(t + q.x));
    sum += 1.0 / length(vec2(
      p.x / (sin(q.x + t) / 0.005), p.y / (cos(q.y + t) / 0.005)));
  }
  return clamp(pow(abs(1.17 - pow(sum / 4.0, 1.4)), 8.0), 0.0, 1.0);
}
`;

// Adds moving water light to a standard material
// Input: material, strength (GLSL number as text)
// Output: the same material
export const addCaustics = (material, strength) => {
  const compile = material.onBeforeCompile;
  const key = material.customProgramCacheKey();

  material.onBeforeCompile = (shader, renderer) => {
    compile.call(material, shader, renderer);
    Object.assign(shader.uniforms, waterUniforms);
    shader.vertexShader = shader.vertexShader
      .replace('#include <common>', `#include <common>\n${VERTEX_HEAD}`)
      .replace(
        '#include <project_vertex>',
        `#include <project_vertex>\n${VERTEX_BODY}`
      );
    shader.fragmentShader = shader.fragmentShader
      .replace('#include <common>', `#include <common>\n${FRAGMENT_HEAD}`)
      .replace(
        '#include <opaque_fragment>',
        `outgoingLight *= 1.0
          + ${strength} * uDaylight * (caustics(vWaterPosition) - 0.2);
        #include <opaque_fragment>`
      );
  };
  material.customProgramCacheKey = () => `${key} caustics ${strength}`;
  return material;
};
