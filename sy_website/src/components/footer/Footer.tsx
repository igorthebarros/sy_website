import { FaEnvelope, FaInstagram, FaWhatsapp } from "react-icons/fa6";
import { Link } from "react-router-dom";
import { useAnalyticsConsent } from "../../analytics/AnalyticsConsentContext";
import { isGa4Configured, trackWhatsAppClick } from "../../analytics/ga4";
import { CONTACT_EMAIL, INSTAGRAM_URL, WHATSAPP_URL } from "../../config";
import "./Footer.css";

export default function Footer() {
  const { openPreferences } = useAnalyticsConsent();

  return (
    <footer id="contact" className="footer">
      <div className="footer-icons">
        <a
          href={INSTAGRAM_URL}
          aria-label="Instagram"
          target="_blank"
          rel="noreferrer"
        >
          <FaInstagram />
        </a>

        <a
          href={WHATSAPP_URL}
          aria-label="WhatsApp"
          target="_blank"
          rel="noreferrer"
          onClick={() => trackWhatsAppClick("footer")}
        >
          <FaWhatsapp />
        </a>

        <a href={`mailto:${CONTACT_EMAIL}`} aria-label="E-mail">
          <FaEnvelope />
        </a>
      </div>
      <Link className="footer-privacy" to="/privacy">
        Política de privacidade e cookies
      </Link>
      {isGa4Configured && (
        <button className="footer-preferences" type="button" onClick={openPreferences}>
          Preferências de privacidade
        </button>
      )}
      <p className="footer-copy opacity-70">© {new Date().getFullYear()} Syella Pinheiro Co.</p>
    </footer>
  );
}