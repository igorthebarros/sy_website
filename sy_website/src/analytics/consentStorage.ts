export const CONSENT_STORAGE_KEY = "syella-analytics-consent";
export const CONSENT_POLICY_VERSION = "1.0";

export type ConsentPreferences = {
  analytics: boolean;
  decidedAt: string;
  policyVersion: string;
};

export type ConsentReadResult = {
  preferences: ConsentPreferences | null;
  storageAvailable: boolean;
};

export function createConsentPreferences(analytics: boolean): ConsentPreferences {
  return {
    analytics,
    decidedAt: new Date().toISOString(),
    policyVersion: CONSENT_POLICY_VERSION,
  };
}

function isStorageException(error: unknown): error is DOMException {
  return (
    typeof DOMException !== "undefined" &&
    error instanceof DOMException &&
    (error.name === "SecurityError" || error.name === "QuotaExceededError")
  );
}

function isIsoTimestamp(value: unknown): value is string {
  if (
    typeof value !== "string" ||
    !/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$/.test(value)
  ) {
    return false;
  }

  const timestamp = Date.parse(value);
  return Number.isFinite(timestamp) && new Date(timestamp).toISOString() === value;
}

export function parseConsentPreferences(value: string | null): ConsentPreferences | null {
  if (value === null) return null;

  let parsed: unknown;
  try {
    parsed = JSON.parse(value);
  } catch (error) {
    if (!(error instanceof SyntaxError)) throw error;
    console.warn("Saved analytics preference is malformed; requesting a new choice.");
    return null;
  }

  if (
    typeof parsed !== "object" ||
    parsed === null ||
    !("analytics" in parsed) ||
    !("decidedAt" in parsed) ||
    !("policyVersion" in parsed) ||
    typeof parsed.analytics !== "boolean" ||
    !isIsoTimestamp(parsed.decidedAt) ||
    parsed.policyVersion !== CONSENT_POLICY_VERSION
  ) {
    console.warn("Saved analytics preference is invalid or outdated; requesting a new choice.");
    return null;
  }

  return {
    analytics: parsed.analytics,
    decidedAt: parsed.decidedAt,
    policyVersion: parsed.policyVersion,
  };
}

export function readConsentPreferences(): ConsentReadResult {
  try {
    return {
      preferences: parseConsentPreferences(window.localStorage.getItem(CONSENT_STORAGE_KEY)),
      storageAvailable: true,
    };
  } catch (error) {
    if (!isStorageException(error)) throw error;
    console.error("Could not read the saved analytics preference.", error);
    return { preferences: null, storageAvailable: false };
  }
}

export function saveConsentPreferences(preferences: ConsentPreferences): boolean {
  try {
    window.localStorage.setItem(CONSENT_STORAGE_KEY, JSON.stringify(preferences));
    return true;
  } catch (error) {
    if (!isStorageException(error)) throw error;
    console.error("Could not save the analytics preference.", error);

    if (!preferences.analytics) {
      try {
        window.localStorage.removeItem(CONSENT_STORAGE_KEY);
      } catch (removeError) {
        if (!isStorageException(removeError)) throw removeError;
        console.error("Could not clear the previously saved analytics preference.", removeError);
      }
    }

    return false;
  }
}
