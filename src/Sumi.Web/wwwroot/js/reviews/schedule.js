const REQUEST_TIMEOUT_MS = 10000;

/**
 * Asks the server when the reviewed items should come back and stores the answer in the deck.
 * @param results `{ item, kind, memory, passed, hadMistake, seconds }`
 */
export async function schedule(url, deck, results) {
  const response = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
    body: JSON.stringify(results),
  });
  if (!response.ok) throw new Error(`Scheduling failed with status ${response.status}`);
  const scheduled = await response.json();
  deck.apply(scheduled);
  return scheduled;
}
