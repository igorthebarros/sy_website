import { FaWhatsapp } from "react-icons/fa6";
import { trackWhatsAppClick } from "../../analytics/ga4";
import { WHATSAPP_URL } from "../../config";
import "./WhatsAppCta.css";

/** Call to action at the end of an album, when the visitor is most convinced. */
export default function WhatsAppCta() {
  return (
    <a
      className="whatsapp-cta"
      href={WHATSAPP_URL}
      target="_blank"
      rel="noreferrer"
      onClick={() => trackWhatsAppClick("album")}
    >
      <FaWhatsapp aria-hidden="true" />
      <span>Gostou deste trabalho? Fale comigo no WhatsApp</span>
    </a>
  );
}
