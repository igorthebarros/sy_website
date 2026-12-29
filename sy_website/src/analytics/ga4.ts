export type WhatsAppCtaLocation = "hero" | "album" | "footer";
export type WhatsAppServiceType = "women_family";

const measurementId = import.meta.env.VITE_GA_MEASUREMENT_ID?.trim() ?? "";
const isMeasurementIdValid = /^G-[A-Z0-9]+$/i.test(measurementId);
const isDebugMode = import.meta.env.VITE_GA_DEBUG === "true";
const scriptId = "syella-ga4-script";
const campaignParameters = new Set([
  "utm_campaign",
  "utm_content",
  "utm_creative_format",
  "utm_id",
  "utm_marketing_tactic",
  "utm_medium",
  "utm_source",
  "utm_source_platform",
  "utm_term",
]);

export const isGa4Configured = isMeasurementIdValid;

if (measurementId && !isMeasurementIdValid) {
  console.error("VITE_GA_MEASUREMENT_ID must be a valid GA4 Measurement ID starting with G-.");
}

declare global {
  interface Window {
    dataLayer?: unknown[][];
    gtag?: (...args: unknown[]) => void;
  }
}

let consentGranted = false;
let initialized = false;
let lastTrackedPagePath: string | null = null;

function ensureGtag(): (...args: unknown[]) => void {
  window.dataLayer = window.dataLayer ?? [];
  window.gtag =
    window.gtag ??
    ((...args: unknown[]) => {
      window.dataLayer?.push(args);
    });
  return window.gtag;
}

function buildPageLocation(pathname: string, search: string): URL {
  const pageLocation = new URL(pathname, window.location.origin);
  for (const [key, value] of new URLSearchParams(search)) {
    const normalizedKey = key.toLowerCase();
    if (campaignParameters.has(normalizedKey)) {
      pageLocation.searchParams.append(normalizedKey, value);
    }
  }
  return pageLocation;
}

export function setAnalyticsConsent(granted: boolean): void {
  const nextConsent = granted && isGa4Configured;
  if (nextConsent === consentGranted) return;
  consentGranted = nextConsent;

  if (!isGa4Configured) return;

  const gtag = ensureGtag();
  const consentUpdate = {
    analytics_storage: consentGranted ? "granted" : "denied",
    ad_storage: "denied",
    ad_user_data: "denied",
    ad_personalization: "denied",
  };

  if (!consentGranted) {
    if (initialized) gtag("consent", "update", consentUpdate);
    return;
  }

  if (initialized) {
    gtag("consent", "update", consentUpdate);
    return;
  }

  gtag("consent", "default", {
    analytics_storage: "denied",
    ad_storage: "denied",
    ad_user_data: "denied",
    ad_personalization: "denied",
  });
  gtag("consent", "update", consentUpdate);
  gtag("js", new Date());
  gtag("config", measurementId, {
    send_page_view: false,
    debug_mode: isDebugMode,
  });

  if (!document.getElementById(scriptId)) {
    const script = document.createElement("script");
    script.id = scriptId;
    script.async = true;
    script.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(measurementId)}`;
    script.onerror = () => {
      console.error("Failed to load the Google Analytics tag.");
    };
    document.head.appendChild(script);
  }

  initialized = true;
}

export function trackPageView(pathname: string, search = ""): void {
  if (!consentGranted || !initialized || !window.gtag) return;

  const pageLocation = buildPageLocation(pathname, search);
  const pagePathWithCampaign = `${pathname}${pageLocation.search}`;
  if (pagePathWithCampaign === lastTrackedPagePath) return;
  window.gtag("event", "page_view", {
    page_path: pathname,
    page_location: pageLocation.href,
    page_title: document.title,
  });
  lastTrackedPagePath = pagePathWithCampaign;
}

export function trackWhatsAppClick(
  location: WhatsAppCtaLocation,
  serviceType?: WhatsAppServiceType,
): void {
  if (!consentGranted || !initialized || !window.gtag) return;

  window.gtag("event", "whatsapp_click", {
    cta_location: location,
    page_path: window.location.pathname,
    page_location: buildPageLocation(window.location.pathname, window.location.search).href,
    ...(serviceType ? { service_type: serviceType } : {}),
  });
}
