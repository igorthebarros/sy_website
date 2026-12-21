import { motion } from "framer-motion";
import { FaChevronDown } from "react-icons/fa6";
import "./Hero.css";

export default function Hero() {
  return (
    <section
      className="hero"
      style={{
        // TODO(content): replace with a real photo from the photographer (open question C1).
        backgroundImage: "url('/sponge.png')",
      }}
    >
      <motion.div
        className="hero-content fade-in"
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        transition={{ duration: 1.2 }}
      >
        <h1 className="hero-title">Syella Pinheiro</h1>
        <p className="hero-subtitle">Casamentos • Aniversários • Infantil</p>
      </motion.div>

      {/* Signals there is more below, so the full-screen Hero doesn't look like the whole page. */}
      <a className="hero-scroll" href="#albums" aria-label="Ver álbuns">
        <FaChevronDown aria-hidden="true" />
      </a>
    </section>
  );
}
