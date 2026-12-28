import { WHATSAPP_URL } from "../../config";
import "./About.css";

export default function About() {
  return (
    <section id="about" className="section about fade-in">
      <div className="about-mark" aria-hidden="true">01 / SOBRE</div>
      <div className="about-copy">
        <p className="eyebrow">UM OLHAR ATENTO A CADA HISTÓRIA</p>
        <h2 className="about-title">Memórias que continuam <em>perto.</em></h2>
        <p className="about-description">
          Fotógrafa em Curitiba, com olhar sensível para conexões, luz e detalhes.
          Registros espontâneos de casamentos, aniversários e infância para guardar
          as histórias como elas foram vividas.
        </p>
        <a className="about-link" href={WHATSAPP_URL} target="_blank" rel="noreferrer">
          Conheça meu trabalho <span aria-hidden="true">↗</span>
        </a>
      </div>
    </section>
  );
}