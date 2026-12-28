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
        <Link to="/#about">Sobre</Link>
        <Link to="/albums">Álbuns</Link>
        <Link to="/#contact" className="nav-contact">Contato</Link>
      </div>
    </motion.nav>
  );
}
