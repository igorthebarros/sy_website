import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

describe("GA4 event collection", () => {
  beforeEach(() => {
    vi.resetModules();
    vi.stubEnv("VITE_GA_MEASUREMENT_ID", "G-TEST123456");
    vi.stubEnv("VITE_GA_DEBUG", "true");
    window.history.replaceState({}, "", "/");
    document.head.innerHTML = "";
    delete window.dataLayer;
    delete window.gtag;
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    window.history.replaceState({}, "", "/");
    document.head.innerHTML = "";
    delete window.dataLayer;
    delete window.gtag;
  });

  it("queues page and WhatsApp events only after consent", async () => {
    const ga4 = await import("./ga4");

    ga4.trackWhatsAppClick("hero", "women_family");
    expect(window.dataLayer).toBeUndefined();

    ga4.setAnalyticsConsent(true);
    window.history.replaceState(
      {},
      "",
      "/albums/3?utm_source=instagram&email=private%40example.com",
    );
    ga4.trackPageView("/albums/3", "?utm_source=instagram&email=private%40example.com");
    ga4.trackPageView("/albums/3", "?utm_source=instagram&email=private%40example.com");
    ga4.trackWhatsAppClick("hero", "women_family");

    expect(document.getElementById("syella-ga4-script")).toHaveAttribute(
      "src",
      "https://www.googletagmanager.com/gtag/js?id=G-TEST123456",
    );
    expect(window.dataLayer).toContainEqual([
      "event",
      "page_view",
      expect.objectContaining({
        page_path: "/albums/3",
        page_location: `${window.location.origin}/albums/3?utm_source=instagram`,
      }),
    ]);
    expect(JSON.stringify(window.dataLayer)).not.toContain("private@example.com");
    expect(
      (window.dataLayer ?? []).filter(
        (command) => command[0] === "event" && command[1] === "page_view",
      ),
    ).toHaveLength(1);
    expect(window.dataLayer).toContainEqual([
      "event",
      "whatsapp_click",
      expect.objectContaining({
        cta_location: "hero",
        page_path: "/albums/3",
        page_location: `${window.location.origin}/albums/3?utm_source=instagram`,
        service_type: "women_family",
      }),
    ]);

    ga4.setAnalyticsConsent(false);
    const eventCountAfterRevocation = (window.dataLayer ?? []).filter(
      (command) => command[0] === "event",
    ).length;
    ga4.trackWhatsAppClick("hero", "women_family");

    expect(
      (window.dataLayer ?? []).filter((command) => command[0] === "event"),
    ).toHaveLength(eventCountAfterRevocation);
  });

  it("does not load the tag when no measurement ID is configured", async () => {
    vi.resetModules();
    vi.stubEnv("VITE_GA_MEASUREMENT_ID", "");
    const ga4 = await import("./ga4");

    ga4.setAnalyticsConsent(true);
    ga4.trackPageView("/");

    expect(ga4.isGa4Configured).toBe(false);
    expect(document.getElementById("syella-ga4-script")).toBeNull();
    expect(window.dataLayer).toBeUndefined();
  });
});
