import { Link } from "react-router-dom";
import { CONTACT_EMAIL } from "../config";
import { usePageMetadata } from "../utils/pageMetadata";
import "./Pages.css";

export default function PrivacyPolicy() {
  usePageMetadata({
    title: "Política de privacidade e cookies | Syella Pinheiro",
    description: "Informações sobre privacidade, cookies, analytics e contato no site Syella Pinheiro.",
  });

  return (
    <main className="section page privacy-policy">
      <Link to="/" className="page-back">← Voltar ao início</Link>
      <h1 className="page-title">Política de privacidade e cookies</h1>
      <p className="privacy-policy-review" role="status">
        Rascunho em revisão. Confirme os itens indicados antes de publicar esta política.
      </p>

      <section>
        <h2>Responsável e contato</h2>
        <p>
          A identificação completa da pessoa ou empresa responsável pelo tratamento de dados
          precisa ser confirmada antes da publicação. Para dúvidas e solicitações relacionadas à
          privacidade, entre em contato pelo{" "}
          <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>.
        </p>
      </section>

      <section>
        <h2>Dados e finalidade</h2>
        <p>
          O site apresenta o portfólio e permite que você acesse os canais de contato da fotógrafa.
          Quando o Google Analytics 4 estiver configurado, ele poderá medir páginas visitadas e
          cliques nos botões de WhatsApp somente após sua autorização para analytics. Os eventos
          utilizam caminhos e títulos de página controlados e a posição do botão; não enviam nomes
          de clientes, telefones ou conteúdo de conversas.
        </p>
        <p>
          Um clique abre o serviço externo do WhatsApp, mas não confirma que uma mensagem foi
          enviada ou recebida. O texto pré-preenchido, se houver, pode ser transmitido ao WhatsApp
          para preparar a conversa; ele só é enviado ao destinatário se você decidir enviar a mensagem.
        </p>
      </section>

      <section>
        <h2>Consentimento, armazenamento e cookies</h2>
        <p>
          A escolha de analytics é guardada neste navegador para lembrar sua preferência. Se você
          aceitar e o GA4 estiver configurado, o Google poderá utilizar cookies de medição, como
          <code> _ga</code> e <code> _ga_*</code>. Você pode alterar ou revogar a autorização em
          “Preferências de privacidade”, no rodapé, quando o GA4 estiver habilitado.
        </p>
        <p>
          Se você revogar a autorização, o site bloqueia novas medições e tenta remover cookies de
          analytics acessíveis neste domínio. A revogação não apaga dados que já tenham sido enviados
          ao Google.
        </p>
      </section>

      <section>
        <h2>Serviços externos e retenção</h2>
        <p>
          O Google Analytics é fornecido pelo Google quando habilitado. O prazo de retenção da
          propriedade e as informações sobre tratamento e eventual transferência internacional
          precisam ser conferidos na configuração e nos termos aplicáveis antes de ativar a coleta
          pública.
        </p>
        <p>
          Independentemente do GA4, o site atualmente solicita fontes ao Google Fonts. Essa conexão
          externa é separada do analytics e deve ser avaliada antes da publicação desta política.
        </p>
      </section>

      <section>
        <h2>Seus direitos</h2>
        <p>
          Você pode usar o contato acima para solicitar informações sobre o tratamento de dados e
          exercer os direitos previstos na legislação aplicável. Os procedimentos e a identificação
          completa do responsável ainda precisam ser confirmados.
        </p>
      </section>
    </main>
  );
}
