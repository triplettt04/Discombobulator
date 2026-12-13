// What a run row must look like, shared by the Worker (src/index.ts) and the importer (scripts/import-jsonl.mjs).
// The mod builds the row in DiscombobulatorCode/Analytics/RunRow.cs. Only the top level is checked here; the
// database reads every other field out of the stored payload (see migrations/).

/**
 * Row schema versions this backend understands. Add one when RunRow.Schema is bumped, and deploy the Worker before
 * releasing the mod. A row with a schema missing here gets a 422, and the mod keeps it queued until it's accepted.
 */
export const KNOWN_SCHEMAS = [1];

/** @typedef {(value: unknown) => boolean} Check */

/** @param {number} max @returns {Check} */
const text = (max) => (value) => typeof value === 'string' && value.length > 0 && value.length <= max;
/** @param {number} max @returns {Check} */
const whole = (max) => (value) => Number.isInteger(value) && /** @type {number} */ (value) >= 0 && /** @type {number} */ (value) <= max;
/** @param {RegExp} pattern @returns {Check} */
const matches = (pattern) => (value) => typeof value === 'string' && pattern.test(value);
/** @type {Check} */
const bool = (value) => typeof value === 'boolean';
/** @type {Check} */
export const isObject = (value) => typeof value === 'object' && value !== null && !Array.isArray(value);
/** @param {Check} check @returns {Check} */
const arrayOf = (check) => (value) => Array.isArray(value) && value.length <= 64 && value.every(check);
/** @param {Check} check @returns {Check} */
const orNull = (check) => (value) => value === null || value === undefined || check(value);

/** Top-level fields of a row, by name. */
const FIELDS = /** @type {Record<string, Check>} */ ({
  schema: (value) => KNOWN_SCHEMAS.includes(/** @type {number} */ (value)),
  run_id: matches(/^[0-9a-f]{32}$/),
  shared_run_id: orNull(matches(/^[0-9a-f]{32}$/)),
  mod_version: text(40),
  mod_source: text(40),
  game_version: text(40),
  build_type: text(40),
  other_mods: arrayOf(text(120)),
  player_hash: matches(/^[0-9a-f]{16}$/),
  character: text(80),
  local_is_disco: bool,
  num_players: whole(16),
  team: arrayOf(text(80)),
  game_mode: text(40),
  ascension: whole(100),
  victory: bool,
  abandoned: bool,
  floor: whole(1000),
  acts_reached: whole(100),
  killed_by: orNull(text(120)),
  playtime: whole(2 ** 31 - 1),
  num_reloads: whole(100_000),
  used_debug: bool,
  run: isObject,
  disco: orNull(isObject),
});

/**
 * Checks a parsed row.
 * @param {unknown} row
 * @returns {string | null} what's wrong, or null when the row is fine
 */
export function rowProblem(row) {
  if (!isObject(row)) return 'The body is not one run.';
  const fields = /** @type {Record<string, unknown>} */ (row);
  for (const [name, check] of Object.entries(FIELDS)) {
    if (!check(fields[name])) return `Missing or wrong: ${name}.`;
  }
  return null;
}
