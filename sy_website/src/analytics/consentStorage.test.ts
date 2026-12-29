import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  CONSENT_POLICY_VERSION,
  CONSENT_STORAGE_KEY,
  createConsentPreferences,
  parseConsentPreferences,
  readConsentPreferences,
  saveConsentPreferences,
} from "./consentStorage";

describe("analytics consent storage", () => {
  beforeEach(() => {
    window.localStorage.clear();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("persists and restores a versioned decision", () => {
    expect(saveConsentPreferences(createConsentPreferences(true))).toBe(true);

    const saved = JSON.parse(window.localStorage.getItem(CONSENT_STORAGE_KEY) ?? "null");
    expect(saved).toMatchObject({
      analytics: true,
      policyVersion: CONSENT_POLICY_VERSION,
    });
    expect(Number.isFinite(Date.parse(saved.decidedAt))).toBe(true);
    expect(readConsentPreferences()).toEqual({ preferences: saved, storageAvailable: true });
  });

  it.each([
    ["legacy value", "accepted"],
    ["malformed JSON", "{"],
    ["outdated policy", JSON.stringify({
      analytics: true,
      decidedAt: "2026-12-29T12:00:00.000Z",
      policyVersion: "0.9",
    })],
    ["invalid timestamp", JSON.stringify({
      analytics: true,
      decidedAt: "yesterday",
      policyVersion: CONSENT_POLICY_VERSION,
    })],
    ["impossible calendar date", JSON.stringify({
      analytics: true,
      decidedAt: "2026-02-30T12:00:00.000Z",
      policyVersion: CONSENT_POLICY_VERSION,
    })],
  ])("fails closed for %s", (_label, value) => {
    vi.spyOn(console, "warn").mockImplementation(() => {});

    expect(parseConsentPreferences(value)).toBeNull();
  });

  it("treats inaccessible storage as no saved consent", () => {
    vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
      throw new DOMException("Blocked", "SecurityError");
    });
    vi.spyOn(console, "error").mockImplementation(() => {});

    expect(readConsentPreferences()).toEqual({ preferences: null, storageAvailable: false });
  });

  it("tries to remove a previously saved acceptance if saving refusal fails", () => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    const removeItem = vi.spyOn(Storage.prototype, "removeItem");
    vi.spyOn(Storage.prototype, "setItem").mockImplementation(() => {
      throw new DOMException("Full", "QuotaExceededError");
    });

    expect(saveConsentPreferences(createConsentPreferences(false))).toBe(false);
    expect(removeItem).toHaveBeenCalledWith(CONSENT_STORAGE_KEY);
  });
});
