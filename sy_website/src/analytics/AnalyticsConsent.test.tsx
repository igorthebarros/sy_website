import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, useNavigate } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  CONSENT_POLICY_VERSION,
  CONSENT_STORAGE_KEY,
  createConsentPreferences,
} from "./consentStorage";

const analytics = vi.hoisted(() => ({
  isGa4Configured: true,
  retryAnalyticsTag: vi.fn(),
  setAnalyticsConsent: vi.fn(),
  trackPageView: vi.fn(),
}));

vi.mock("./ga4", () => analytics);

import { AnalyticsConsentProvider } from "./AnalyticsConsent";
import { useAnalyticsConsent } from "./AnalyticsConsentContext";

function NavigateToAlbum() {
  const navigate = useNavigate();
  return (
    <button type="button" onClick={() => navigate("/albums/3")}>
      Open album
    </button>
  );
}

function OpenPreferences() {
  const { openPreferences } = useAnalyticsConsent();
  return (
    <button type="button" onClick={openPreferences}>
      Reopen preferences
    </button>
  );
}

function renderConsent(path = "/") {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <AnalyticsConsentProvider>
        <p>Site content</p>
        <NavigateToAlbum />
        <OpenPreferences />
      </AnalyticsConsentProvider>
    </MemoryRouter>,
  );
}

describe("AnalyticsConsentProvider", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  beforeEach(() => {
    window.localStorage.clear();
    vi.clearAllMocks();
  });

  it("starts with privacy choices and no analytics before consent", () => {
    renderConsent();

    expect(screen.getByRole("heading", { name: "Suas preferências de privacidade" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Política de privacidade e cookies" })).toHaveAttribute(
      "href",
      "/privacy",
    );
    expect(analytics.setAnalyticsConsent).not.toHaveBeenCalledWith(true, "/");
    expect(analytics.trackPageView).not.toHaveBeenCalled();
  });

  it("explains when the saved preference cannot be read", () => {
    vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
      throw new DOMException("Blocked", "SecurityError");
    });
    vi.spyOn(console, "error").mockImplementation(() => {});

    renderConsent();

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Não foi possível acessar ou salvar sua preferência neste navegador. Ela vale apenas nesta visita.",
    );
    expect(analytics.setAnalyticsConsent).not.toHaveBeenCalledWith(true, "/");
  });

  it("persists a versioned acceptance and enables analytics", () => {
    renderConsent();

    fireEvent.click(screen.getByRole("button", { name: "Aceitar analytics" }));

    const saved = JSON.parse(window.localStorage.getItem(CONSENT_STORAGE_KEY) ?? "null");
    expect(saved).toMatchObject({ analytics: true, policyVersion: CONSENT_POLICY_VERSION });
    expect(Number.isFinite(Date.parse(saved.decidedAt))).toBe(true);
    expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(true, "/");
    expect(analytics.trackPageView).toHaveBeenCalledWith("/");
    expect(screen.queryByRole("heading", { name: "Suas preferências de privacidade" })).not.toBeInTheDocument();
  });

  it("persists rejection without enabling analytics", () => {
    renderConsent();

    fireEvent.click(screen.getByRole("button", { name: "Recusar" }));

    expect(JSON.parse(window.localStorage.getItem(CONSENT_STORAGE_KEY) ?? "null")).toMatchObject({
      analytics: false,
      policyVersion: CONSENT_POLICY_VERSION,
    });
    expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(false, "/");
    expect(analytics.trackPageView).not.toHaveBeenCalled();
    expect(screen.queryByRole("heading", { name: "Suas preferências de privacidade" })).not.toBeInTheDocument();
  });

  it("respects a saved acceptance and tracks the current route", () => {
    window.localStorage.setItem(
      CONSENT_STORAGE_KEY,
      JSON.stringify(createConsentPreferences(true)),
    );

    renderConsent("/albums/3");

    expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(true, "/albums/3");
    expect(analytics.trackPageView).toHaveBeenCalledWith("/albums/3");
    expect(screen.queryByRole("heading", { name: "Suas preferências de privacidade" })).not.toBeInTheDocument();
  });

  it("updates consent from storage events in another tab", async () => {
    window.localStorage.setItem(
      CONSENT_STORAGE_KEY,
      JSON.stringify(createConsentPreferences(true)),
    );
    renderConsent();

    const refusal = createConsentPreferences(false);
    window.localStorage.setItem(CONSENT_STORAGE_KEY, JSON.stringify(refusal));
    window.dispatchEvent(new StorageEvent("storage", { key: CONSENT_STORAGE_KEY }));

    await waitFor(() => expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(false, "/"));
  });

  it("lets a visitor close reopened preferences without changing the saved choice", () => {
    const saved = createConsentPreferences(true);
    window.localStorage.setItem(CONSENT_STORAGE_KEY, JSON.stringify(saved));
    renderConsent();

    fireEvent.click(screen.getByRole("button", { name: "Reopen preferences" }));
    expect(screen.getByText("Preferência atual: analytics aceito.")).toBeInTheDocument();
    fireEvent.click(screen.getByRole("button", { name: "Fechar preferências" }));

    expect(screen.queryByRole("heading", { name: "Suas preferências de privacidade" })).not.toBeInTheDocument();
    expect(JSON.parse(window.localStorage.getItem(CONSENT_STORAGE_KEY) ?? "null")).toEqual(saved);
  });

  it("tracks SPA route changes after consent", async () => {
    window.localStorage.setItem(
      CONSENT_STORAGE_KEY,
      JSON.stringify(createConsentPreferences(true)),
    );

    renderConsent();
    fireEvent.click(screen.getByRole("button", { name: "Open album" }));

    await waitFor(() => expect(analytics.trackPageView).toHaveBeenLastCalledWith("/albums/3"));
  });
});
