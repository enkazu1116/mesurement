const DRAFT_PREFIX = "measurement_draft_v1:";

export function saveDraft(key, jsonPayload) {
  try {
    window.localStorage.setItem(DRAFT_PREFIX + key, jsonPayload);
    return true;
  } catch (err) {
    console.warn("[offline-draft] Failed to save draft:", err);
    return false;
  }
}

export function loadDraft(key) {
  try {
    return window.localStorage.getItem(DRAFT_PREFIX + key);
  } catch {
    return null;
  }
}

export function removeDraft(key) {
  try {
    window.localStorage.removeItem(DRAFT_PREFIX + key);
    return true;
  } catch {
    return false;
  }
}

export function listDraftKeys() {
  const keys = [];
  try {
    for (let i = 0; i < window.localStorage.length; i++) {
      const k = window.localStorage.key(i);
      if (k && k.startsWith(DRAFT_PREFIX)) {
        keys.push(k.substring(DRAFT_PREFIX.length));
      }
    }
  } catch {
    // ignore storage access restrictions
  }
  return keys;
}

export function isOnline() {
  return typeof navigator !== "undefined" ? navigator.onLine !== false : true;
}

export function registerConnectivityListener(dotNetRef) {
  const notify = () => {
    dotNetRef.invokeMethodAsync("OnConnectivityChanged", isOnline());
  };
  window.addEventListener("online", notify);
  window.addEventListener("offline", notify);
  return {
    dispose: () => {
      window.removeEventListener("online", notify);
      window.removeEventListener("offline", notify);
    },
  };
}
