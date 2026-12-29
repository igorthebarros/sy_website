# Plano de mensuração e conversão para WhatsApp

> **Data:** 2026-12-29
> **Status:** Integração frontend implementada na branch `feature/ga4-whatsapp-lead-tracking`; a validação real depende dos IDs GA4, das propriedades e dos ambientes.
> **Escopo:** Medir como visitantes chegam ao site, clicam para abrir o WhatsApp e se tornam leads e clientes. Este documento não configura as propriedades GA4.

## Andamento da implementação

- A aplicação usa Basic Consent Mode v2: não carrega `gtag.js` antes da autorização; recusa e estado sem decisão mantêm a coleta bloqueada.
- A preferência é versionada em `localStorage`; decisões legadas, inválidas ou de outra versão falham fechadas, e atualizações entre abas são sincronizadas.
- A revogação bloqueia o envio pelo mecanismo `ga-disable`, atualiza os quatro estados de consentimento, remove eventos ainda enfileirados e tenta expirar cookies `_ga*` acessíveis.
- A falha de carregamento do script não marca a tag como operacional nem envia eventos; uma tentativa posterior depende de nova ação explícita de aceite.
- `page_view` manual acompanha rotas válidas da SPA e deduplica efeitos repetidos; o evento inicial após aceite também é registrado.
- `whatsapp_click` identifica o CTA do Hero, de álbum ou do rodapé. Clique não é considerado mensagem recebida ou lead.
- Contexto enviado ao GA4 usa rotas permitidas, títulos fixos e referrer sem query/fragmento; nomes dinâmicos de álbuns não são usados.
- URLs de evento removem parâmetros livres e preservam somente UTMs iniciais com formato validado; campanhas não devem conter identificadores pessoais.
- Vite recebe `VITE_GA_MEASUREMENT_ID` e `VITE_GA_DEBUG` no build Docker. Com o ID vazio, não há tag nem banner.
- Sinais e personalização de publicidade permanecem desativados no código. A medição automática de histórico e cliques externos ainda precisa ser revisada nas propriedades GA4.
- A rota `/privacy` está disponível como rascunho; identificação completa do responsável, retenção, transferência internacional e análise da conexão ao Google Fonts precisam de confirmação.
- **Ainda pendente:** IDs distintos de teste e produção, ajustes de medição otimizada, domínio de pré-produção, validação em DebugView/Tag Assistant e aprovação da política antes de ativar coleta pública.
- `generate_lead` ainda não é enviado automaticamente: uma abertura de WhatsApp não confirma que a pessoa enviou mensagem. Até existir integração aprovada, a confirmação fica no WhatsApp Business/planilha/CRM.

## 1. Objetivo

Usar dados para melhorar a atração e a conversão do site sem confundir um clique no botão com uma conversa ou um lead. O resultado esperado é conseguir responder:

- Quais canais trazem visitantes que iniciam conversas pelo WhatsApp?
- Quais páginas, tipos de ensaio e posições de CTA geram mais conversas?
- Que proporção dessas conversas corresponde a potenciais clientes e vira agendamento?
- Que mudanças no site melhoram esses resultados, especialmente em dispositivos móveis?

## 2. Métricas e definições

### Métrica principal

**Leads qualificados atribuídos ao site por 100 sessões do site**

`leads qualificados atribuídos ao site / sessões do site × 100`

Um lead só conta como qualificado quando a fotógrafa confirma que a pessoa tem interesse em um serviço oferecido e pode avançar para orçamento ou agendamento. Definir critérios operacionais antes de começar a comparar resultados.

### Métricas de diagnóstico

| Métrica | Definição | Uso |
|---|---|---|
| Sessões do site | Sessões medidas pelo GA4 | Base para as taxas e comparação dos canais |
| Taxa de clique no WhatsApp | Sessões com pelo menos um `whatsapp_click` ÷ sessões | Identifica atrito antes de sair do site |
| Conversas iniciadas pelo site | Novas conversas recebidas com origem atribuída ao site | Confirma que a pessoa enviou uma mensagem; não é igual ao clique |
| Qualificação de leads | Leads qualificados ÷ conversas iniciadas | Avalia se o tráfego atrai o público certo |
| Taxa de agendamento | Agendamentos ÷ leads qualificados | Avalia o resultado comercial |
| Desempenho por CTA | Cliques e leads por localização do CTA, página e dispositivo | Orienta testes de texto, posição e contexto |

O navegador não consegue confirmar se uma visitante enviou a mensagem depois de abrir o WhatsApp. Portanto, o site mede o clique; a conversa e a qualificação precisam ser registradas no WhatsApp Business, numa planilha/CRM ou, futuramente, por integração aprovada com a plataforma do WhatsApp.

## 3. Ferramentas

### GA4 para tráfego e interações no site

Usar **Google Analytics 4 (GA4)** para sessões, origem do tráfego, visualizações de página e cliques nos CTAs. Para esta primeira etapa, preferir a tag do Google diretamente no site; introduzir Google Tag Manager apenas se houver necessidade real de gerir outras tags de marketing. Evitar instalar a mesma configuração pelos dois caminhos, o que pode duplicar eventos.

Eventos planejados:

- `page_view`: uma visualização por entrada e por mudança de rota da aplicação.
- `whatsapp_click`: clique num CTA do WhatsApp, com parâmetros controlados:
  - `cta_location`: `hero`, `album`, `footer` ou outro ponto nomeado;
  - `service_type`: categoria estruturada e conhecida pelo contexto; atualmente o Hero envia `women_family`;
  - `page_path`: caminho da página, sem dados pessoais.
- `generate_lead`: somente quando houver uma conversa recebida e confirmada como lead. Não disparar no clique.
- `booking_confirmed`: opcional numa etapa posterior, se houver uma forma consistente de confirmar agendamentos.

O GA4 pode coletar cliques de saída pela medição otimizada. Se isso estiver ativado junto com `whatsapp_click`, tratar o evento automático `click` apenas como diagnóstico e usar uma única fonte para o KPI, evitando somar duas vezes o mesmo clique. Na configuração inicial, preferir o evento manual identificado por CTA como fonte oficial.

### WhatsApp Business e registro de leads

Na primeira versão, usar uma mensagem pré-preenchida que ajude a atribuir a origem, por exemplo: “Oi, Syella! Vim pelo site e gostaria de saber sobre [tipo de ensaio].” O texto deve ser breve e a visitante ainda precisa enviá-lo.

Usar etiquetas no WhatsApp Business, ou uma planilha/CRM, para registrar ao menos:

- origem (`site`, `Instagram`, `Google`, `indicação`, `outro`);
- serviço de interesse;
- status (`novo`, `qualificado`, `agendado`, `não convertido`);
- data da primeira conversa.

Não incluir telefone, nome ou conteúdo de mensagens nos eventos do GA4. Se a operação crescer, avaliar uma integração com WhatsApp Business Platform/CRM para registrar conversas confirmadas sem depender da classificação manual.

### UTMs para aquisição

Adicionar parâmetros UTM padronizados aos links que levam **ao site**, como bio do Instagram, Perfil da Empresa no Google e campanhas. Exemplo de convenção:

- `utm_source`: `instagram`, `google_business_profile`;
- `utm_medium`: `organic_social`, `local`, `paid_social`;
- `utm_campaign`: nome curto e estável da campanha;
- `utm_content`: posição ou criativo, quando necessário.

Manter os mesmos nomes de origem, mídia e campanha em todos os links para que os relatórios não sejam fragmentados.

## 4. Compatibilidade com Vite e Docker

O frontend usa Vite e é compilado para arquivos estáticos servidos pelo Nginx. O Dockerfile atual executa `npm run build` durante a construção da imagem. No Vite, variáveis `VITE_*` são incorporadas ao bundle durante o build; configurar uma variável apenas no ambiente de execução do container não altera os arquivos já compilados.

Na implementação:

1. Configurar `VITE_GA_MEASUREMENT_ID` no ambiente de build do frontend.
2. Adicionar um `ARG`/`ENV` apropriado ao estágio de build do Dockerfile antes de `npm run build`.
3. Passar o argumento de build no serviço `web` do Docker Compose.
4. Passar o mesmo argumento em qualquer pipeline de CI/CD que construa a imagem sem usar o Compose.
5. Fazer builds separados com IDs diferentes para teste e produção. Se o ID estiver ausente, o site deve continuar funcionando sem enviar eventos.
6. Usar `VITE_GA_DEBUG` somente em builds de teste, nunca como configuração permanente para visitantes de produção.

O ID de medição é público e pode estar no bundle; não é uma credencial secreta. Não colocar tokens, senhas ou chaves privadas em variáveis `VITE_*`.

## 5. Ambientes e configuração

Manter propriedades GA4 distintas para **teste/pré-produção** e **produção**, para não misturar navegação de desenvolvimento com dados reais. O desenvolvimento local deve ficar sem ID de produção. A pré-produção usa o ID de teste e pode habilitar depuração.

Dependências para avançar:

- acesso de administradora à conta Google Analytics;
- ID de medição de teste e ID de produção;
- domínio público e URL de pré-produção;
- pessoa responsável por classificar conversas e atualizar os status de lead;
- decisão documentada sobre privacidade, cookies e consentimento antes da publicação das tags.

Revisar aviso de privacidade e requisitos aplicáveis à LGPD. O modo de consentimento do Google é um recurso técnico; não substitui a decisão de privacidade nem a avaliação jurídica.

### Ajustes manuais necessários nas propriedades GA4

Como os page views são controlados pelo React Router, desative na medição otimizada do fluxo Web a opção **Alterações na página de acordo com os eventos do histórico de navegação**. Desative também cliques de saída automáticos e outras medições automáticas que possam duplicar `whatsapp_click` ou coletar URLs de WhatsApp. Mantenha Google Signals, personalização de anúncios e coleta de dados fornecidos por usuários desabilitados.

Ative ocultação de e-mails e redaction de parâmetros sensíveis como defesa adicional. Esses controles não substituem a sanitização implementada no frontend. Revise os eventos de rede automáticos na pré-produção, porque nem todo evento automático é controlado pelo mesmo toggle da interface GA4.

O `page_referrer` é reduzido ao domínio externo ou a uma rota interna permitida, sem query string ou fragmento. Os UTMs são capturados da URL inicial, validados e descartados quando repetidos, malformados ou suspeitos de conter telefone/e-mail. Ainda assim, padronize campanhas com valores curtos e não pessoais.

O consentimento em `localStorage` é uma preferência armazenada somente neste navegador; não é um registro centralizado nem prova de consentimento. A revogação interrompe futuras medições e tenta limpar cookies `_ga*` acessíveis, mas não apaga eventos já recebidos pelo Google.

## 6. Plano de testes

### 6.1 Testes automatizados locais

Adicionar testes focados junto aos testes existentes do frontend:

- ausência de `VITE_GA_MEASUREMENT_ID` não quebra a aplicação nem envia eventos;
- nenhum evento é enfileirado antes do aceite; a configuração do GA4 é inicializada uma vez;
- revogação define `ga-disable`, nega os quatro estados, remove eventos pendentes e limpa cookies `_ga*` acessíveis;
- reaceite permite uma nova visualização válida sem reproduzir eventos enfileirados antes da revogação;
- mudança de rota válida gera `page_view`; efeitos repetidos, hash e query sem relevância não duplicam visualizações;
- rotas não permitidas, título dinâmico de álbum, referrer com query e parâmetros que aparentam PII não entram no payload;
- consentimento legado/inválido falha fechado; falhas de `localStorage` e sincronização entre abas não habilitam coleta indevida;
- a política de privacidade é acessível sem Measurement ID ou consentimento;
- a função que constrói o link `wa.me` codifica espaços e acentos corretamente e preserva o número esperado;
- cada CTA chama `whatsapp_click` uma única vez, com `cta_location` correto;
- eventos não contêm texto livre da mensagem, telefone ou outros dados pessoais;
- a navegação para o WhatsApp não faz os testes unitários abrirem um serviço externo.

Os testes unitários mockam a camada de analytics. Eles verificam o contrato do código, não substituem a validação de uma tag real.

Executar na pasta `sy_website`:

```bash
npm test
npm run lint
npx tsc --noEmit -p tsconfig.app.json
npm run build
```

### 6.2 Smoke tests locais

Com o build local e o ID de teste, conferir:

- a home e as rotas de álbuns carregam sem erros;
- o número, o texto pré-preenchido e o destino do WhatsApp estão corretos;
- os CTAs do Hero, das páginas de álbum e do rodapé registram a localização esperada;
- navegação entre rotas gera apenas uma visualização de página por rota;
- teclado, link e abertura em nova aba continuam funcionando;
- sem configuração de analytics, a navegação principal continua íntegra.

Não enviar tráfego local para a propriedade de produção.

### 6.3 Pré-produção

Antes do lançamento público:

1. Construir a imagem Docker com o ID da propriedade de teste.
2. Validar eventos e parâmetros em GA4 DebugView e Google Tag Assistant.
3. Testar em desktop e em celular, incluindo Safari/iOS, Chrome/Android e WhatsApp Web quando disponíveis.
4. Confirmar que a pessoa precisa enviar a mensagem e que o teste não é contado como lead real.
5. Testar consentimento aceito/recusado, se houver banner ou mecanismo de consentimento.
6. Verificar que o domínio de teste e o ID de teste não aparecem na imagem/configuração de produção.
7. Confirmar no navegador que não há requisições para `googletagmanager.com` nem cookies `_ga*` antes do aceite ou após a recusa/revogação.

### 6.4 Produção

Após o deploy:

- verificar o domínio, a tag e uma navegação real no Tag Assistant/GA4;
- fazer um único smoke test controlado dos CTAs, marcado como teste interno para não entrar na contagem de leads;
- confirmar que o ID de produção está no bundle e o ID de teste não;
- revisar novamente a abertura do WhatsApp em celular e computador;
- não ativar filtros permanentes de exclusão antes de validar cuidadosamente a regra: dados excluídos pelo filtro não podem ser recuperados.

## 7. Acompanhamento após o deploy

### Primeiro dia

- Confirmar chegada de `page_view` e `whatsapp_click` na propriedade correta.
- Verificar duplicidade, parâmetros ausentes, origem do tráfego e erros de carregamento.
- Conferir que o CTA abre a conversa esperada e que as mensagens recebidas podem ser identificadas como vindas do site.

### Primeiras duas semanas

- Revisar semanalmente sessões, cliques, conversas reais, leads qualificados e agendamentos.
- Separar os resultados por origem, dispositivo, página e localização do CTA.
- Estabelecer uma linha de base antes de declarar que uma alteração melhorou a conversão.

### Rotina mensal

- Atualizar um painel ou relatório curto com os quatro resultados do funil: sessões → cliques → conversas → leads/agendamentos.
- Registrar as mudanças de conteúdo e interface feitas no período.
- Priorizar a maior perda do funil e testar uma mudança por vez, como texto do botão, mensagem pré-preenchida ou destaque do CTA.
- Quando o volume for baixo, tratar variações pequenas como inconclusivas; complementar os números perguntando a novos contatos como encontraram a fotógrafa e o que os levou a chamar.

### Guardrail de experiência

Monitorar a experiência móvel e os Core Web Vitals, sem otimizar apenas para cliques se isso piorar a qualidade das conversas, a acessibilidade ou o desempenho do site.

## 8. Critérios de conclusão

O plano está operacional quando:

- produção e pré-produção enviam dados a propriedades diferentes;
- ausência de ID não quebra o site;
- cada CTA de WhatsApp envia um único evento identificável por localização;
- a pré-produção passou pelos testes de rota, desktop, celular, Tag Assistant e DebugView;
- conversas reais são registradas fora do evento de clique e podem ser atribuídas ao site;
- há uma rotina e um relatório para revisar sessões, conversas, leads qualificados e agendamentos após o deploy;
- o tratamento de analytics e cookies foi revisado e documentado antes do lançamento.

## 9. Referências

- [Google Analytics: configurar uma propriedade para site](https://support.google.com/analytics/answer/9304153?hl=pt-BR)
- [Google Analytics: medição otimizada e cliques de saída](https://support.google.com/analytics/answer/9216061?hl=pt-BR)
- [GA4: eventos recomendados, incluindo `generate_lead`](https://developers.google.com/analytics/devguides/collection/ga4/reference/events#generate_lead)
- [Google Analytics: DebugView](https://support.google.com/analytics/answer/7201382?hl=pt-BR)
- [Google Tag Assistant](https://support.google.com/tagassistant/answer/10039345?hl=pt-BR)
- [Vite: variáveis de ambiente e modos](https://vite.dev/guide/env-and-mode.html)
- [WhatsApp: links de conversa e mensagens pré-preenchidas](https://faq.whatsapp.com/5913398998672934)
- [ANPD: Guia Orientativo Cookies e Proteção de Dados Pessoais](https://www.gov.br/anpd/pt-br/centrais-de-conteudo/materiais-educativos-e-publicacoes/guia-orientativo-cookies-e-protecao-de-dados-pessoais.pdf)
- [Google: modo de consentimento](https://developers.google.com/tag-platform/security/guides/consent?hl=pt-BR)
