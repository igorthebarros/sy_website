import { useEffect, useState, type ReactNode } from "react";
import { useLocation } from "react-router-dom";
import { AnalyticsConsentContext } from "./AnalyticsConsentContext";
import {
  isGa4Configured,
  setAnalyticsConsent,
  trackPageView,
} from "./ga4";
import "./AnalyticsConsent.css";

const CONSENT_STORAGE_KEY = "syella-analytics-consent";

type ConsentChoice = "accepted" | "rejected" | null;

function isStorageException(error: unknown): error is DOMException {
  return (
    error instanceof DOMException &&
    (error.name === "SecurityError" || error.name === "QuotaExceededError")
  );
}

function readConsentChoice(): ConsentChoice {
  try {
    const storedChoice = window.localStorage.getItem(CONSENT_STORAGE_KEY);
    return storedChoice === "accepted" || storedChoice === "rejected" ? storedChoice : null;
  } catch (error) {
    if (isStorageException(error)) {
      console.error("Could not read the saved analytics preference.", error);
      return null;
    }
    throw error;
  }
}

function saveConsentChoice(choice: Exclude<ConsentChoice, null>): boolean {
  try {
    window.localStorage.setItem(CONSENT_STORAGE_KEY, choice);
    return true;
  } catch (error) {
    if (isStorageException(error)) {
      console.error("Could not save the analytics preference.", error);
      return false;
    }
    throw error;
  }
}

export function AnalyticsConsentProvider({ children }: { children: ReactNode }) {
  const { pathname, search } = useLocation();
  const [choice, setChoice] = useState<ConsentChoice>(readConsentChoice);
  const [preferencesOpen, setPreferencesOpen] = useState(choice === null);
  const [storageUnavailable, setStorageUnavailable] = useState(false);

  useEffect(() => {
    setAnalyticsConsent(choice === "accepted");
  }, [choice]);

  useEffect(() => {
    if (choice === "accepted") {
      trackPageView(pathname, search);
    }
  }, [choice, pathname, search]);

  function chooseConsent(nextChoice: Exclude<ConsentChoice, null>) {
    const wasSaved = saveConsentChoice(nextChoice);
    setStorageUnavailable(!wasSaved);
    setChoice(nextChoice);
    setPreferencesOpen(!wasSaved);
    setAnalyticsConsent(nextChoice === "accepted");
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
            <h2 id="analytics-consent-title">Estatísticas do site</h2>
            <p>
              Com sua permissão, usamos o Google Analytics para entender como o site é utilizado
              e melhorá-lo. Não enviamos o conteúdo das conversas do WhatsApp ao Analytics. Você
              pode alterar sua escolha em “Preferências de privacidade”, no rodapé.
            </p>
            {storageUnavailable && (
              <p className="analytics-consent-error" role="alert">
                Não foi possível salvar sua preferência neste navegador. Ela vale para esta visita.
              </p>
            )}
          </div>
          <div className="analytics-consent-actions">
            <button
              className="analytics-consent-accept"
              type="button"
              onClick={() => chooseConsent("accepted")}
            >
              Aceitar analytics
            </button>
            <button
              className="analytics-consent-reject"
              type="button"
              onClick={() => chooseConsent("rejected")}
            >
              Recusar
            </button>
          </div>
        </aside>
      )}
    </AnalyticsConsentContext.Provider>
  );
}
