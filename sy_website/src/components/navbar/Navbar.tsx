import { motion } from "framer-motion";
import { Link } from "react-router-dom";
import "./Navbar.css";

export default function Navbar() {
  return (
    <motion.nav
      className="navbar"
      aria-label="Navegação principal"
      initial={{ y: -80 }}
      animate={{ y: 0 }}
    >
      <Link to="/" className="gold brand">Syella Pinheiro</Link>

      <div className="nav-links">
        <Link to="/albums">Álbuns</Link>
        <Link to="/#contact" state={{ scrollTarget: "contact" }} className="nav-contact">Contato</Link>
        <Link to="/#about" state={{ scrollTarget: "about" }}>Sobre</Link>
      </div>
    </motion.nav>
  );
}
