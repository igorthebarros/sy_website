import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const MEASUREMENT_ID = "G-TEST123456";
const disableProperty = `ga-disable-${MEASUREMENT_ID}`;

describe("GA4 event collection", () => {
  let originalReferrer: PropertyDescriptor | undefined;

  beforeEach(() => {
    vi.resetModules();
    vi.stubEnv("VITE_GA_MEASUREMENT_ID", MEASUREMENT_ID);
    vi.stubEnv("VITE_GA_DEBUG", "true");
    window.history.replaceState(
      {},
      "",
      "/albums/3?utm_source=instagram&utm_campaign=portfolio-2026&utm_content=4141999999999&email=private%40example.com",
    );
    originalReferrer = Object.getOwnPropertyDescriptor(document, "referrer");
    Object.defineProperty(document, "referrer", {
      configurable: true,
      value: "https://source.example/private?email=private%40example.com#contact",
    });
    document.head.innerHTML = "";
    document.cookie = "_ga=visitor; path=/";
    document.cookie = "_ga_TEST123456=visitor; path=/";
    delete window.dataLayer;
    delete window.gtag;
    Reflect.deleteProperty(window, disableProperty);
  });

  afterEach(() => {
    vi.unstubAllEnvs();
    vi.restoreAllMocks();
    window.history.replaceState({}, "", "/");
    document.head.innerHTML = "";
    document.cookie = "_ga=; Max-Age=0; path=/";
    document.cookie = "_ga_TEST123456=; Max-Age=0; path=/";
    delete window.dataLayer;
    delete window.gtag;
    Reflect.deleteProperty(window, disableProperty);
    if (originalReferrer) {
      Object.defineProperty(document, "referrer", originalReferrer);
    } else {
      Object.defineProperty(document, "referrer", { configurable: true, value: "" });
    }
  });

  it("blocks collection by default and queues safe events only after consent", async () => {
    document.title = "Nome de cliente que não deve ser enviado";
    const ga4 = await import("./ga4");

    expect(Reflect.get(window, disableProperty)).toBe(true);
    ga4.trackWhatsAppClick("hero", "women_family");
    expect(window.dataLayer).toBeUndefined();

    ga4.setAnalyticsConsent(true, "/albums/3");
    ga4.trackPageView("/albums/3");
    ga4.trackPageView("/albums/3");
    ga4.trackWhatsAppClick("hero", "women_family");

    const commands = window.dataLayer ?? [];
    expect(commands[0]).toEqual(["consent", "default", expect.objectContaining({
      analytics_storage: "denied",
      ad_storage: "denied",
      ad_user_data: "denied",
      ad_personalization: "denied",
    })]);
    expect(commands[1]).toEqual(["consent", "update", expect.objectContaining({
      analytics_storage: "granted",
      ad_storage: "denied",
      ad_user_data: "denied",
      ad_personalization: "denied",
    })]);
    expect(commands).toContainEqual([
      "config",
      MEASUREMENT_ID,
      expect.objectContaining({
        send_page_view: false,
        allow_google_signals: false,
        allow_ad_personalization_signals: false,
        page_title: "Detalhes do álbum | Syella Pinheiro",
      }),
    ]);
    expect(document.getElementById("syella-ga4-script")).toHaveAttribute(
      "src",
      `https://www.googletagmanager.com/gtag/js?id=${MEASUREMENT_ID}`,
    );
    expect(Reflect.get(window, disableProperty)).toBe(false);

    const pageView = commands.find(
      (command) => command[0] === "event" && command[1] === "page_view",
    );
    expect(pageView).toEqual([
      "event",
      "page_view",
      expect.objectContaining({
        page_path: "/albums/3",
        page_location: `${window.location.origin}/albums/3?utm_source=instagram&utm_campaign=portfolio-2026`,
        page_title: "Detalhes do álbum | Syella Pinheiro",
        page_referrer: "https://source.example",
      }),
    ]);
    expect(JSON.stringify(commands)).not.toContain("private@example.com");
    expect(JSON.stringify(commands)).not.toContain("4141999999999");

    ga4.trackPageView("/albums/4");
    ga4.trackPageView("/albums/3");
    expect(
      (window.dataLayer ?? []).filter(
        (command) => command[0] === "event" && command[1] === "page_view",
      ),
    ).toHaveLength(3);
    expect(
      (window.dataLayer ?? []).filter(
        (command) => command[0] === "event" && command[1] === "whatsapp_click",
      ),
    ).toHaveLength(1);
  });

  it("blocks and removes queued events on revocation, then permits a fresh view after reacceptance", async () => {
    const ga4 = await import("./ga4");

    ga4.setAnalyticsConsent(true, "/albums/3");
    ga4.trackPageView("/albums/3");
    ga4.trackWhatsAppClick("album");
    expect(window.dataLayer?.some((command) => command[0] === "event")).toBe(true);

    ga4.setAnalyticsConsent(false, "/albums/3");
    expect(Reflect.get(window, disableProperty)).toBe(true);
    expect(document.cookie).not.toContain("_ga");
    expect(window.dataLayer).toContainEqual([
      "consent",
      "update",
      expect.objectContaining({
        analytics_storage: "denied",
        ad_storage: "denied",
        ad_user_data: "denied",
        ad_personalization: "denied",
      }),
    ]);
    ga4.trackWhatsAppClick("album");
    expect(window.dataLayer?.some((command) => command[0] === "event")).toBe(false);

    ga4.setAnalyticsConsent(true, "/albums/3");
    ga4.trackPageView("/albums/3");
    expect(
      (window.dataLayer ?? []).filter(
        (command) => command[0] === "event" && command[1] === "page_view",
      ),
    ).toHaveLength(1);
  });

  it("clears existing analytics cookies when consent is refused before a grant", async () => {
    const ga4 = await import("./ga4");

    ga4.setAnalyticsConsent(false);

    expect(Reflect.get(window, disableProperty)).toBe(true);
    expect(document.cookie).not.toContain("_ga");
  });

  it("retries a failed tag load only after consent is reaffirmed", async () => {
    vi.spyOn(console, "error").mockImplementation(() => {});
    const ga4 = await import("./ga4");

    ga4.setAnalyticsConsent(true, "/");
    const failedScript = document.getElementById("syella-ga4-script");
    expect(failedScript).not.toBeNull();
    ga4.trackPageView("/");

    failedScript?.dispatchEvent(new Event("error"));
    expect(Reflect.get(window, disableProperty)).toBe(true);
    expect(document.getElementById("syella-ga4-script")).toBeNull();
    expect(window.dataLayer?.some((command) => command[0] === "event")).toBe(false);
    ga4.trackPageView("/albums/3");
    expect(window.dataLayer?.some((command) => command[0] === "event")).toBe(false);

    ga4.setAnalyticsConsent(true, "/albums/3");
    ga4.retryAnalyticsTag("/albums/3");
    expect(Reflect.get(window, disableProperty)).toBe(false);
    expect(document.getElementById("syella-ga4-script")).not.toBeNull();
    ga4.trackPageView("/albums/3");
    expect(
      (window.dataLayer ?? []).filter(
        (command) => command[0] === "event" && command[1] === "page_view",
      ),
    ).toHaveLength(1);
  });

  it("does not send data for unknown routes or when no measurement ID is configured", async () => {
    const ga4 = await import("./ga4");

    ga4.setAnalyticsConsent(true, "/albums/customer@example.com");
    ga4.trackPageView("/albums/customer@example.com");
    expect(
      (window.dataLayer ?? []).filter((command) => command[0] === "event"),
    ).toHaveLength(0);

    document.head.innerHTML = "";
    delete window.dataLayer;
    delete window.gtag;
    Reflect.deleteProperty(window, disableProperty);
    vi.resetModules();
    vi.stubEnv("VITE_GA_MEASUREMENT_ID", "");
    const unconfiguredGa4 = await import("./ga4");

    unconfiguredGa4.setAnalyticsConsent(true, "/");
    unconfiguredGa4.trackPageView("/");

    expect(unconfiguredGa4.isGa4Configured).toBe(false);
    expect(document.getElementById("syella-ga4-script")).toBeNull();
    expect(window.dataLayer).toBeUndefined();
  });
});
