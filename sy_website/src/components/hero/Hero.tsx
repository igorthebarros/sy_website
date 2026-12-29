import type { MouseEvent } from "react";
import { motion } from "framer-motion";
import landingPhoto from "../../assets/syella-landing.jpeg";
import { trackWhatsAppClick } from "../../analytics/ga4";
import { WHATSAPP_URL } from "../../config";
import "./Hero.css";

/** Albums when there are any; otherwise the next section (About), so the cue always leads somewhere. */
function scrollToNextSection(event: MouseEvent<HTMLAnchorElement>) {
  const target = document.getElementById("albums") ?? document.getElementById("about");
  if (target) {
    event.preventDefault();
    target.scrollIntoView({ behavior: "smooth" });
  }
}

export default function Hero() {
  return (
    <section className="hero" aria-labelledby="hero-title">
      <div className="hero-layout">
        <motion.div
          className="hero-content fade-in"
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.7 }}
        >
          <p className="eyebrow">FOTOGRAFIA COM AFETO</p>
          <h1 className="hero-title" id="hero-title">
            O agora,
            <em>para sempre.</em>
          </h1>
          <p className="hero-subtitle">
            Retratos de mulheres em todas as fases da vida e memórias de família.
          </p>
          <div className="hero-actions">
            <a className="hero-link-primary" href="#albums" onClick={scrollToNextSection}>
              Ver álbuns <span aria-hidden="true">↗</span>
            </a>
            <a
              className="hero-link-secondary"
              href={WHATSAPP_URL}
              target="_blank"
              rel="noreferrer"
              onClick={() => trackWhatsAppClick("hero", "women_family")}
            >
              Vamos conversar
            </a>
          </div>
        </motion.div>

        <div className="hero-visual">
          <img
            className="hero-image"
            src={landingPhoto}
            alt="Mulher relaxando em poltrona durante ensaio fotográfico"
            fetchPriority="high"
          />
          <p className="hero-image-caption">Curitiba · Paraná</p>
        </div>
      </div>
    </section>
  );
}
