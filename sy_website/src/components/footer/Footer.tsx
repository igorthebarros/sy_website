import { FaEnvelope, FaInstagram, FaWhatsapp } from "react-icons/fa6";
import { CONTACT_EMAIL, INSTAGRAM_URL, WHATSAPP_URL } from "../../config";
import "./Footer.css";

export default function Footer() {
  return (
    <footer id="contact" className="footer">
      <div className="footer-icons">
        <a
          href={INSTAGRAM_URL}
          target="_blank"
          rel="noreferrer"
        >
          <FaInstagram />
        </a>

        <a
          href={WHATSAPP_URL}
          target="_blank"
          rel="noreferrer"
        >
          <FaWhatsapp />
        </a>

        <a href={`mailto:${CONTACT_EMAIL}`}>
          <FaEnvelope />
        </a>
      </div>
      <p className="footer-copy opacity-70">© {new Date().getFullYear()} Syella Pinheiro Co.</p>
    </footer>
  );
}