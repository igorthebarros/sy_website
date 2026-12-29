export type WhatsAppCtaLocation = "hero" | "album" | "footer";
export type WhatsAppServiceType = "women_family";

type AnalyticsPageContext = {
  page_path: string;
  page_location: string;
  page_title: string;
  page_referrer: string;
};

type CampaignParameters = Record<string, string>;
type ScriptStatus = "idle" | "loading" | "loaded" | "failed";

const measurementId = import.meta.env.VITE_GA_MEASUREMENT_ID?.trim() ?? "";
const isMeasurementIdValid = /^G-[A-Z0-9]+$/i.test(measurementId);
const isDebugMode = import.meta.env.VITE_GA_DEBUG === "true";
const scriptId = "syella-ga4-script";
const disableProperty = `ga-disable-${measurementId}`;
const campaignParameterNames = new Set([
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
const initialCampaignParameters = readCampaignParameters(window.location.search);
const deniedConsent = {
  analytics_storage: "denied",
  ad_storage: "denied",
  ad_user_data: "denied",
  ad_personalization: "denied",
};
const grantedConsent = {
  analytics_storage: "granted",
  ad_storage: "denied",
  ad_user_data: "denied",
  ad_personalization: "denied",
};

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
let tagConfigured = false;
let scriptStatus: ScriptStatus = "idle";
let firstPageViewSent = false;
let lastTrackedPagePath: string | null = null;
let lastPageLocation: string | null = null;
let currentPageContext: AnalyticsPageContext | null = null;

if (isGa4Configured) {
  Object.assign(window, { [disableProperty]: true });
}

function readCampaignParameters(search: string): CampaignParameters {
  const candidates = new Map<string, string[]>();

  for (const [rawKey, value] of new URLSearchParams(search)) {
    const key = rawKey.toLowerCase();
    if (!campaignParameterNames.has(key)) continue;
    candidates.set(key, [...(candidates.get(key) ?? []), value]);
  }

  return Object.fromEntries(
    [...candidates.entries()].flatMap(([key, values]) =>
      values.length === 1 && isSafeCampaignValue(values[0])
        ? [[key, values[0]]]
        : [],
    ),
  );
}

function isSafeCampaignValue(value: string | undefined): value is string {
  if (!value || !/^[A-Za-z][A-Za-z0-9._-]{0,63}$/.test(value)) return false;
  if (/\d{7,}/.test(value)) return false;
  return !/^[\d().\s+-]+$/.test(value);
}

function getPageRoute(pathname: string): { path: string; title: string } | null {
  if (pathname === "/") return { path: "/", title: "Início | Syella Pinheiro" };
  if (pathname === "/albums") return { path: "/albums", title: "Álbuns | Syella Pinheiro" };
  if (pathname === "/privacy") {
    return { path: "/privacy", title: "Política de privacidade | Syella Pinheiro" };
  }

  const albumMatch = /^\/albums\/([1-9]\d*)$/.exec(pathname);
  if (!albumMatch || !Number.isSafeInteger(Number(albumMatch[1]))) return null;

  return {
    path: `/albums/${albumMatch[1]}`,
    title: "Detalhes do álbum | Syella Pinheiro",
  };
}

function safeReferrer(referrer: string): string {
  if (!referrer) return "";

  try {
    const url = new URL(referrer);
    if (url.protocol !== "http:" && url.protocol !== "https:") return "";
    if (url.origin !== window.location.origin) return url.origin;

    const route = getPageRoute(url.pathname);
    return route ? `${url.origin}${route.path}` : url.origin;
  } catch (error) {
    if (error instanceof TypeError) return "";
    throw error;
  }
}

function createPageContext(
  pathname: string,
  includeInitialCampaigns: boolean,
): AnalyticsPageContext | null {
  const route = getPageRoute(pathname);
  if (!route) return null;

  const pageLocation = new URL(route.path, window.location.origin);
  const campaignParameters = includeInitialCampaigns
    ? initialCampaignParameters
    : {};
  for (const [key, value] of Object.entries(campaignParameters)) {
    pageLocation.searchParams.set(key, value);
  }

  const referrer =
    lastPageLocation ??
    safeReferrer(document.referrer);

  return {
    page_path: route.path,
    page_location: pageLocation.href,
    page_title: route.title,
    page_referrer: referrer,
  };
}

function fallbackPageContext(): AnalyticsPageContext {
  return {
    page_path: "/",
    page_location: new URL("/", window.location.origin).href,
    page_title: "Página do site | Syella Pinheiro",
    page_referrer: safeReferrer(document.referrer),
  };
}

function ensureGtag(): (...args: unknown[]) => void {
  window.dataLayer = window.dataLayer ?? [];
  window.gtag =
    window.gtag ??
    ((...args: unknown[]) => {
      window.dataLayer?.push(args);
    });
  return window.gtag;
}

function setCollectionBlocked(blocked: boolean): void {
  if (isGa4Configured) {
    Object.assign(window, { [disableProperty]: blocked });
  }
}

function applyPageContext(gtag: (...args: unknown[]) => void, context: AnalyticsPageContext): void {
  currentPageContext = context;
  gtag("set", context);
}

function purgeQueuedEvents(): void {
  if (scriptStatus === "loaded" || !window.dataLayer) return;
  const retainedCommands = window.dataLayer.filter((command) => command[0] !== "event");
  window.dataLayer.splice(0, window.dataLayer.length, ...retainedCommands);
}

function getCookieDomain(): string | undefined {
  const hostname = window.location.hostname;
  if (hostname === "localhost" || /^[\d.:]+$/.test(hostname)) return undefined;
  return hostname;
}

function clearAnalyticsCookies(): void {
  function getAnalyticsCookieNames(): string[] | null {
    try {
      return document.cookie
        .split(";")
        .map((cookie) => cookie.trim().split("=")[0])
        .filter((name) => /^_ga(?:_|$)/.test(name));
    } catch (error) {
      if (!(error instanceof DOMException)) throw error;
      console.error("Could not inspect Google Analytics cookies during revocation.", error);
      return null;
    }
  }

  const cookieNames = getAnalyticsCookieNames();
  if (!cookieNames) return;

  const paths = new Set<string>(["/"]);
  const segments = window.location.pathname.split("/").filter(Boolean);
  let path = "";
  for (const segment of segments) {
    path += `/${segment}`;
    paths.add(path);
  }

  const domain = getCookieDomain();
  for (const name of cookieNames) {
    for (const cookiePath of paths) {
      try {
        document.cookie = `${encodeURIComponent(name)}=; Max-Age=0; path=${cookiePath}; SameSite=Lax${domain ? `; domain=${domain}` : ""}`;
        document.cookie = `${encodeURIComponent(name)}=; Max-Age=0; path=${cookiePath}; SameSite=Lax`;
      } catch (error) {
        if (!(error instanceof DOMException)) throw error;
        console.error("Could not clear a Google Analytics cookie during revocation.", error);
      }
    }
  }

  const remainingCookies = getAnalyticsCookieNames();
  if (remainingCookies && remainingCookies.length > 0) {
    console.error("Some Google Analytics cookies could not be cleared during revocation.");
  }
}

function loadTag(): void {
  if (scriptStatus === "loading" || scriptStatus === "loaded") return;

  const existingScript = document.getElementById(scriptId);
  if (existingScript) {
    scriptStatus = "loading";
    return;
  }

  const script = document.createElement("script");
  script.id = scriptId;
  script.async = true;
  script.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(measurementId)}`;
  script.onload = () => {
    scriptStatus = "loaded";
    if (!consentGranted) {
      setCollectionBlocked(true);
      purgeQueuedEvents();
    }
  };
  script.onerror = () => {
    scriptStatus = "failed";
    script.remove();
    setCollectionBlocked(true);
    lastTrackedPagePath = null;
    firstPageViewSent = false;
    purgeQueuedEvents();
    console.error("Failed to load the Google Analytics tag.");
  };

  scriptStatus = "loading";
  document.head.appendChild(script);
}

export function setAnalyticsConsent(
  granted: boolean,
  pathname = window.location.pathname,
): void {
  if (!isGa4Configured) return;

  if (!granted) {
    consentGranted = false;
    setCollectionBlocked(true);
    purgeQueuedEvents();
    if (tagConfigured) ensureGtag()("consent", "update", deniedConsent);
    clearAnalyticsCookies();
    lastTrackedPagePath = null;
    lastPageLocation = null;
    currentPageContext = null;
    return;
  }

  const gtag = ensureGtag();
  const context =
    createPageContext(pathname, !firstPageViewSent) ?? fallbackPageContext();

  if (!consentGranted) {
    consentGranted = true;
    setCollectionBlocked(false);

    if (!tagConfigured) {
      gtag("consent", "default", deniedConsent);
      gtag("consent", "update", grantedConsent);
      gtag("js", new Date());
      gtag("config", measurementId, {
        ...context,
        send_page_view: false,
        debug_mode: isDebugMode,
        allow_google_signals: false,
        allow_ad_personalization_signals: false,
        ...(getCookieDomain() ? { cookie_domain: getCookieDomain() } : {}),
      });
      tagConfigured = true;
    } else {
      gtag("consent", "update", grantedConsent);
    }
  }

  applyPageContext(gtag, context);
  if (!tagConfigured || scriptStatus === "idle") loadTag();
}

export function retryAnalyticsTag(pathname = window.location.pathname): void {
  if (!isGa4Configured || !consentGranted || scriptStatus !== "failed") return;

  const gtag = ensureGtag();
  const context = createPageContext(pathname, !firstPageViewSent) ?? fallbackPageContext();
  setCollectionBlocked(false);
  gtag("consent", "update", grantedConsent);
  applyPageContext(gtag, context);
  loadTag();
}

export function trackPageView(pathname: string): void {
  if (!consentGranted || !tagConfigured || scriptStatus === "failed" || !window.gtag) return;

  const context =
    createPageContext(pathname, !firstPageViewSent);
  if (!context || context.page_path === lastTrackedPagePath) return;

  applyPageContext(window.gtag, context);
  window.gtag("event", "page_view", context);
  firstPageViewSent = true;
  lastTrackedPagePath = context.page_path;
  lastPageLocation = new URL(context.page_path, window.location.origin).href;
}

export function trackWhatsAppClick(
  location: WhatsAppCtaLocation,
  serviceType?: WhatsAppServiceType,
): void {
  if (!consentGranted || !tagConfigured || scriptStatus === "failed" || !window.gtag) return;

  const route = getPageRoute(window.location.pathname);
  if (!route) return;
  const context =
    currentPageContext?.page_path === route.path
      ? currentPageContext
      : createPageContext(route.path, false);
  if (!context) return;

  applyPageContext(window.gtag, context);
  window.gtag("event", "whatsapp_click", {
    ...context,
    cta_location: location,
    ...(serviceType ? { service_type: serviceType } : {}),
  });
}
