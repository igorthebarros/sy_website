import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { MemoryRouter, useNavigate } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";

const analytics = vi.hoisted(() => ({
  isGa4Configured: true,
  setAnalyticsConsent: vi.fn(),
  trackPageView: vi.fn(),
}));

vi.mock("./ga4", () => analytics);

import { AnalyticsConsentProvider } from "./AnalyticsConsent";

function NavigateToAlbum() {
  const navigate = useNavigate();
  return (
    <button type="button" onClick={() => navigate("/albums/3")}>
      Open album
    </button>
  );
}

function renderConsent(path = "/") {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <AnalyticsConsentProvider>
        <p>Site content</p>
        <NavigateToAlbum />
      </AnalyticsConsentProvider>
    </MemoryRouter>,
  );
}

describe("AnalyticsConsentProvider", () => {
  beforeEach(() => {
    window.localStorage.clear();
    vi.clearAllMocks();
  });

  it("starts with analytics choices and does not enable collection before consent", () => {
    renderConsent();

    expect(screen.getByRole("heading", { name: "Estatísticas do site" })).toBeInTheDocument();
    expect(analytics.setAnalyticsConsent).not.toHaveBeenCalledWith(true);
    expect(analytics.trackPageView).not.toHaveBeenCalled();
  });

  it("persists acceptance and enables analytics", () => {
    renderConsent();

    fireEvent.click(screen.getByRole("button", { name: "Aceitar analytics" }));

    expect(window.localStorage.getItem("syella-analytics-consent")).toBe("accepted");
    expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(true);
    expect(analytics.trackPageView).toHaveBeenCalledWith("/", "");
    expect(screen.queryByRole("heading", { name: "Estatísticas do site" })).not.toBeInTheDocument();
  });

  it("persists rejection without enabling analytics", () => {
    renderConsent();

    fireEvent.click(screen.getByRole("button", { name: "Recusar" }));

    expect(window.localStorage.getItem("syella-analytics-consent")).toBe("rejected");
    expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(false);
    expect(analytics.trackPageView).not.toHaveBeenCalled();
    expect(screen.queryByRole("heading", { name: "Estatísticas do site" })).not.toBeInTheDocument();
  });

  it("respects a previously saved acceptance and tracks the current route", () => {
    window.localStorage.setItem("syella-analytics-consent", "accepted");

    renderConsent("/albums/3");

    expect(analytics.setAnalyticsConsent).toHaveBeenCalledWith(true);
    expect(analytics.trackPageView).toHaveBeenCalledWith("/albums/3", "");
    expect(screen.queryByRole("heading", { name: "Estatísticas do site" })).not.toBeInTheDocument();
  });

  it("tracks SPA route changes once after consent", async () => {
    window.localStorage.setItem("syella-analytics-consent", "accepted");

    renderConsent();
    fireEvent.click(screen.getByRole("button", { name: "Open album" }));

    await waitFor(() =>
      expect(analytics.trackPageView).toHaveBeenLastCalledWith("/albums/3", ""),
    );
  });
});
