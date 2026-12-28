export const results = { passed: 0, failed: 0 };

// Runs one test and records the result
// Input: name (string), fn (function that throws on failure)
// Output: none
export const test = (name, fn) => {
  try {
    fn();
    results.passed += 1;
  } catch (error) {
    results.failed += 1;
    console.error(`FAIL ${name}\n  ${error.stack}`);
  }
};

// Creates a repeatable random source (mulberry32)
// Input: seed (integer)
// Output: function returning numbers from 0 to 1
export const seededRandom = (seed) => {
  let state = seed;

  return () => {
    let mixed;

    state = (state + 0x6d2b79f5) | 0;
    mixed = Math.imul(state ^ (state >>> 15), 1 | state);
    mixed = (mixed + Math.imul(mixed ^ (mixed >>> 7), 61 | mixed)) ^ mixed;
    return ((mixed ^ (mixed >>> 14)) >>> 0) / 4294967296;
  };
};
