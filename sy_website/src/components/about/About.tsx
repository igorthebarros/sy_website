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
          <p className="eyebrow">UM OLHAR ATENTO A CADA HISTÓRIA</p>
          <h2 className="about-title">Oi, eu sou a <em>Syella.</em></h2>
          <div className="about-description">
            <p>
              Sou fotógrafa de mulheres e famílias, moro em Curitiba e tenho um carinho especial
              por tudo aquilo que um dia vai deixar saudade.
            </p>
            <p>
              Sou dessas pessoas que gostam de revisitar fotografias antigas, reparar nos detalhes
              e lembrar de como as coisas eram. Tenho um apego enorme às pequenas particularidades
              de quem amo e acredito que muito do meu olhar como fotógrafa vem daí.
            </p>
            <p>
              Fotografar mulheres é uma das partes que mais amo no meu trabalho. Me encanta conhecer
              tantas personalidades, histórias e formas diferentes de existir. Das mais tímidas às
              mais expansivas, das mais sérias às que riem de nervoso na primeira foto.
            </p>
            <p>
              Gosto de conversar, entender, observar e descobrir, junto com cada mulher, como ela
              gostaria de se enxergar.
            </p>
            <p>
              É muito bonito perceber o quanto uma fotografia pode mudar a maneira como nos vemos hoje
              e o quanto ela pode significar daqui a alguns anos.
            </p>
            <p className="about-emphasis">E é justamente por isso que eu fotografo.</p>
            <p className="about-signature">Syella Pinheiro</p>
          </div>
          <a className="about-link" href={INSTAGRAM_URL} target="_blank" rel="noreferrer">
            Conheça meu trabalho <span aria-hidden="true">↗</span>
          </a>
        </div>
      </div>
    </section>
  );
}