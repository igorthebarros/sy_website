import type { MouseEvent } from "react";
import { motion } from "framer-motion";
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

export default function Hero({ coverPhotoUrl }: { coverPhotoUrl?: string }) {
  return (
    <section className="hero" aria-labelledby="hero-title">
      <div className="hero-layout">
        <motion.div
          className="hero-content fade-in"
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.7 }}
        >
          <p className="eyebrow">FOTOGRAFIA COM SENSIBILIDADE</p>
          <h1 className="hero-title" id="hero-title">
            Syella <em>Pinheiro</em>
          </h1>
          <p className="hero-subtitle">Casamentos, aniversários e infância</p>
          <div className="hero-actions">
            <a className="hero-link-primary" href="#albums" onClick={scrollToNextSection}>
              Ver álbuns <span aria-hidden="true">↗</span>
            </a>
            <a className="hero-link-secondary" href={WHATSAPP_URL} target="_blank" rel="noreferrer">
              Vamos conversar
            </a>
          </div>
        </motion.div>

        <div className={`hero-visual${coverPhotoUrl ? "" : " hero-visual-empty"}`}>
          {coverPhotoUrl ? (
            <img className="hero-image" src={coverPhotoUrl} alt="" fetchPriority="high" />
          ) : (
            <div className="hero-image-placeholder" aria-hidden="true">
              <span>SP</span>
            </div>
          )}
          <p className="hero-image-caption">Curitiba · Paraná</p>
        </div>
      </div>
    </section>
  );
}
