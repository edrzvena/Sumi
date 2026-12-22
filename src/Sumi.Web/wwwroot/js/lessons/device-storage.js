const nothing = { getItem: () => null, setItem: () => {} };

/** localStorage, or a stand-in when the browser blocks it. */
export function deviceStorage() {
  try {
    return window.localStorage ?? nothing;
  } catch {
    return nothing;
  }
}
