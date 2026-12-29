import { useEffect, useState, type ReactNode } from "react";
import { Link, useLocation } from "react-router-dom";
import { AnalyticsConsentContext } from "./AnalyticsConsentContext";
import {
  isGa4Configured,
  retryAnalyticsTag,
  setAnalyticsConsent,
  trackPageView,
} from "./ga4";
import {
  CONSENT_STORAGE_KEY,
  createConsentPreferences,
  readConsentPreferences,
  saveConsentPreferences,
  type ConsentPreferences,
} from "./consentStorage";
import "./AnalyticsConsent.css";

export function AnalyticsConsentProvider({ children }: { children: ReactNode }) {
  const { pathname } = useLocation();
  const [initialConsent] = useState(readConsentPreferences);
  const [choice, setChoice] = useState<ConsentPreferences | null>(initialConsent.preferences);
  const [preferencesOpen, setPreferencesOpen] = useState(choice === null);
  const [storageUnavailable, setStorageUnavailable] = useState(!initialConsent.storageAvailable);

  useEffect(() => {
    setAnalyticsConsent(choice?.analytics === true, pathname);
  }, [choice, pathname]);

  useEffect(() => {
    if (choice?.analytics) trackPageView(pathname);
  }, [choice, pathname]);

  useEffect(() => {
    function syncConsentFromStorage(event: StorageEvent) {
      if (event.key !== CONSENT_STORAGE_KEY && event.key !== null) return;

      const nextConsent = readConsentPreferences();
      setAnalyticsConsent(nextConsent.preferences?.analytics === true, pathname);
      setChoice(nextConsent.preferences);
      setPreferencesOpen(nextConsent.preferences === null);
      setStorageUnavailable(!nextConsent.storageAvailable);
    }

    window.addEventListener("storage", syncConsentFromStorage);
    return () => window.removeEventListener("storage", syncConsentFromStorage);
  }, [pathname]);

  function chooseConsent(analytics: boolean) {
    const nextChoice = createConsentPreferences(analytics);
    const wasSaved = saveConsentPreferences(nextChoice);
    setStorageUnavailable(!wasSaved);
    setChoice(nextChoice);
    setPreferencesOpen(!wasSaved);
    setAnalyticsConsent(analytics, pathname);
    if (analytics) retryAnalyticsTag(pathname);
  }

  const showBanner =
    isGa4Configured && (preferencesOpen || choice === null);

  return (
    <AnalyticsConsentContext.Provider
      value={{
        openPreferences: () => {
          if (isGa4Configured) setPreferencesOpen(true);
        },
      }}
    >
      {children}
      {showBanner && (
        <aside className="analytics-consent" aria-labelledby="analytics-consent-title">
          <div className="analytics-consent-copy">
            <h2 id="analytics-consent-title">Suas preferências de privacidade</h2>
            <p id="analytics-consent-description">
              Com sua autorização, utilizamos o Google Analytics para entender como nosso site é
              utilizado e melhorar sua experiência. Você pode alterar sua escolha a qualquer momento.
            </p>
            <Link to="/privacy">Política de privacidade e cookies</Link>
            {choice && (
              <p className="analytics-consent-current" aria-live="polite">
                Preferência atual: analytics {choice.analytics ? "aceito" : "recusado"}.
              </p>
            )}
            {storageUnavailable && (
              <p className="analytics-consent-error" role="alert">
                Não foi possível acessar ou salvar sua preferência neste navegador. Ela vale apenas nesta visita.
              </p>
            )}
          </div>
          <div
            className="analytics-consent-actions"
            role="group"
            aria-label="Escolha sobre analytics"
            aria-describedby="analytics-consent-description"
          >
            <button
              className="analytics-consent-reject"
              type="button"
              onClick={() => chooseConsent(false)}
            >
              Recusar
            </button>
            <button
              className="analytics-consent-accept"
              type="button"
              onClick={() => chooseConsent(true)}
            >
              Aceitar analytics
            </button>
            {choice && (
              <button
                className="analytics-consent-close"
                type="button"
                onClick={() => setPreferencesOpen(false)}
              >
                Fechar preferências
              </button>
            )}
          </div>
        </aside>
      )}
    </AnalyticsConsentContext.Provider>
  );
}
