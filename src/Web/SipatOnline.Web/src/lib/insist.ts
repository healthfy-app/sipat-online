/** How long until each new try, in milliseconds: in all, longer than the server takes to come back with a new version. */
const waits = [700, 2_500, 8_000];

/**
 * Asks again for what the network did not bring, a few times and further and further apart, before giving up on it: a
 * phone going from the Wi-Fi to its own network loses what was on its way, and gets it a moment later.
 */
export async function insist<Answer>(ask: () => Promise<Answer>, between = waits): Promise<Answer> {
  for (const wait of between) {
    try { return await ask(); } catch { await new Promise(resolve => { window.setTimeout(resolve, wait); }); }
  }
  return ask();
}
