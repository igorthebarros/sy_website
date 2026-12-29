import { createContext, useContext } from "react";

export type ConsentContextValue = {
  openPreferences: () => void;
};

export const AnalyticsConsentContext = createContext<ConsentContextValue | null>(null);

export function useAnalyticsConsent(): ConsentContextValue {
  const context = useContext(AnalyticsConsentContext);
  if (!context) {
    throw new Error("useAnalyticsConsent must be used inside AnalyticsConsentProvider.");
  }
  return context;
}
