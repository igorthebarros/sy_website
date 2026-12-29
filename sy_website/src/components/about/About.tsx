import { INSTAGRAM_URL } from "../../config";
import aboutPhoto from "../../assets/syella-about.jpeg";
import "./About.css";

export default function About() {
  return (
    <section id="about" className="section about fade-in">
      <div className="about-mark" aria-hidden="true">SOBRE</div>
      <div className="about-layout">
        <figure className="about-photo">
          <img src={aboutPhoto} alt="Syella Pinheiro segurando uma câmera em ambiente externo" />
        </figure>
        <div className="about-copy">
          <p className="eyebrow">UM OLHAR PARA CADA FASE</p>
          <h2 className="about-title">Oi, eu sou a <em>Syella.</em></h2>
          <div className="about-description">
            <p>
              Sou a Syella, fotógrafa em Curitiba. Registro mulheres em todas as fases da vida e
              famílias em seus momentos de afeto, encontro e transformação.
            </p>
            <p>
              Quero que cada pessoa se reconheça nas fotografias de hoje e possa reviver esses
              momentos com carinho no amanhã, mesmo depois de muitos anos.
            </p>
            <p className="about-emphasis">E é justamente por isso que eu fotografo.</p>
          </div>
          <a className="about-link" href={INSTAGRAM_URL} target="_blank" rel="noreferrer">
            Conheça meu trabalho <span aria-hidden="true">↗</span>
          </a>
        </div>
      </div>
    </section>
  );
}