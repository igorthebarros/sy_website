# Como um site de fotógrafo converte clientes, e como aplicar no SY Photography

> **Data:** 2026-12-21 · **Atualizado:** 2026-12-27, com a decisão de colocar Sobre antes dos Álbuns e remover a galeria do Instagram
> **Contexto:** pesquisa feita antes da Onda 4 (álbuns no frontend) para decidir onde e como mostrar os álbuns enviados pelo Telegram.
> **Objetivo do site:** portfólio público para **prospecção de clientes**. O visitante só vê as fotos, com zoom; não edita nem apaga nada.

---

## 1. Resumo

- **Os álbuns ficam na home depois de Sobre**, conforme decisão de 2026-12-27. A pesquisa originalmente recomendava colocá-los logo abaixo do Hero; a ordem final prioriza a apresentação da fotógrafa antes do portfólio.
- **A home mostra uma seleção curta** (os 6 álbuns mais recentes), com um link para ver todos. Cada álbum tem a própria página, com as fotos e o zoom.
- **O que mais pesa na conversão, além da posição:**
  - velocidade (fotos leves);
  - celular funcionando bem;
  - contato fácil, que aqui é o WhatsApp;
  - confiança (depoimentos).
- **Nível de evidência:** não há estudo controlado comparando portfólio na home com página separada. A recomendação combina pesquisa de atenção (Nielsen Norman Group) com o consenso de guias do mercado de fotografia, que são opinião de quem vende plataformas. O correto é **medir depois de publicar** (seção 6).

---

## 2. O que a pesquisa mostra

### 2.1 Atenção e rolagem (pesquisa de usabilidade)

| Achado | Fonte | Tipo de evidência |
|---|---|---|
| Em 2018, 57% do tempo de leitura ficava na primeira tela, e a atenção caía rápido abaixo dela. Em 2010 eram 80%. | [NN/g: Scrolling and Attention](https://www.nngroup.com/articles/scrolling-and-attention/), [NN/g 2010](https://www.nngroup.com/alertbox/scrolling-attention.html) | Estudo de rastreamento ocular |
| O que está abaixo da primeira tela recebe, em média, 84% menos atenção. | [NN/g: The Fold Manifesto](https://nngroup.com/articles/page-fold-manifesto) | Síntese de estudos da NN/g |
| As pessoas rolam a página ou clicam **só quando o que veem promete algo de valor**. | [NN/g: Information Foraging](https://www.nngroup.com/videos/scrolling-information-foraging/) | Modelo de comportamento da NN/g |
| Um bloco que ocupa a tela inteira dá a "ilusão de completude": a pessoa acha que a página terminou ali. | [Univ. St Andrews](https://digitalcommunications.wp.st-andrews.ac.uk/2020/09/21/scrolling-and-the-illusion-of-completeness/) | Artigo baseado na NN/g |
| Num carrossel a maioria vê só o primeiro item; numa grade tudo fica visível e é mais fácil de percorrer com os olhos. | [Yale](https://yalesites.yale.edu/community/requests/better-alternatives-to-carousels-how-yalesites-prioritizes-user-experience), [Adobe](https://blog.adobe.com/en/publish/2017/04/10/xd-essentials-carousels) | Fontes secundárias que citam a NN/g |

**O que isso significa aqui:**
- Uma página separada, acessível só pelo menu, exige exatamente o clique que muitos visitantes não dão.
- Uma seção no fim da home recebe pouca atenção.
- A pesquisa recomenda **logo depois do Hero**, com um sinal claro de que há mais conteúdo abaixo; a decisão final de 2026-12-27 coloca Sobre antes dos álbuns.

### 2.2 Boas práticas de sites de fotógrafos de casamento

Os guias de PhotoShelter, Fstoppers, Format, Zenfolio e Pixpa concordam nestes pontos:

1. **A home mostra o trabalho.** O visitante precisa entender em segundos o que a fotógrafa faz ([PhotoShelter](https://go.photoshelter.com/photographers/blog/the-photographers-checklist-for-designing-an-outstanding-homepage/)).
2. **Seleção curta e bem escolhida.** Despejar tudo funciona pior. Os números variam entre os guias: 10 a 15 imagens em um, 20 a 30 em outro ([Fstoppers](https://fstoppers.com/business/13-signs-your-photography-website-costing-clients-900709), [Zenfolio](https://zenfolio.com/wedding-photography/how-to-build-portfolio-website/)).
3. **Organizar por ensaio ou evento** ajuda o cliente a se imaginar no próprio casamento ([Zenfolio](https://zenfolio.com/wedding-photography/how-to-build-portfolio-website/)).
4. **Contato fácil**, no menu e no rodapé ([Pixpa](https://www.pixpa.com/blog/wedding-photographer-websites), [Format](https://www.format.com/magazine/resources/photography/photography-website-checklist)).
5. **Prova social:** 3 a 5 depoimentos de casais aumentam a confiança ([PhotoShelter](https://go.photoshelter.com/photographers/blog/the-photographers-checklist-for-designing-an-outstanding-homepage/)).
6. **Celular em primeiro lugar.** Um guia atribui 60% dos pedidos de orçamento ao celular, mas isso vem de uma fonte só ([Avoxan](https://avoxan.pages.dev/blog/wedding-photographer-teardown)).
7. **Velocidade:** páginas lentas aparecem sempre ligadas a mais desistência. Num relato, um fotógrafo reduziu a taxa de saída imediata de 72% para 30% ao simplificar o site ([Fstoppers](https://fstoppers.com/education/real-reason-most-photography-websites-fail-904857), [DreamHost](https://www.dreamhost.com/blog/photography-website-examples/)).
8. **Texto na página ajuda no Google.** Fotos sozinhas não aparecem nas buscas; título, descrição e palavras-chave em texto, sim ([Fstoppers](https://fstoppers.com/business/13-signs-your-photography-website-costing-clients-900709)).

### 2.3 O caminho do visitante até virar cliente

```
Descobre o site  →  Vê o trabalho  →  Confia  →  Entra em contato
(Instagram, Google,  (álbuns, logo     (depoimentos,  (WhatsApp, a um
 indicação)           no início)        sobre)         toque de distância)
```

Cada passo perde gente. O site precisa encurtar o caminho entre **ver o trabalho** e **entrar em contato**.

---

## 3. Como o site está hoje (antes da Onda 4)

- **Página única:** Navbar, Hero ("Syella Pinheiro" / "Casamentos • Aniversários • Infantil"), Sobre, Galeria do Instagram (até 12 fotos) e Rodapé.
- **Rodapé:** links para Instagram, WhatsApp e e-mail. O WhatsApp está só no fim da página.
- **Sobre:** ainda com fotos de exemplo do Unsplash e texto genérico.
- **Zoom:** já existe, pela biblioteca `react-photo-view`.
- **Rotas:** o `react-router-dom` está instalado, mas não é usado.
- **SEO:** o título é `sy_website`, o idioma está como `en` e não há descrição nem imagem de compartilhamento.
- **Celular:** há TODOs no CSS do Hero e da Galeria.
- **Peso das fotos:** a API (Onda 3) entrega a **foto original**. Fotos enviadas como arquivo no Telegram podem ter de 10 a 20 MB.

---

## 4. Como adaptar no nosso projeto

### 4.1 Estrutura da home (ordem proposta)

```
┌─────────────────────────────────────────────┐
│ Navbar: Álbuns · Sobre · Contato             │
├─────────────────────────────────────────────┤
│ HERO  Syella Pinheiro                        │
│       Casamentos • Aniversários • Infantil   │
│       ⌄ (indica que há mais abaixo)          │
├─────────────────────────────────────────────┤
│ SOBRE (história da fotógrafa)                │
├─────────────────────────────────────────────┤
│ ÁLBUNS (6 mais recentes, em grade)           │
│ [capa] [capa] [capa]                         │
│ [capa] [capa] [capa]                         │
│        Ver todos os álbuns →                 │
├─────────────────────────────────────────────┤
│ DEPOIMENTOS (futuro)                         │
├─────────────────────────────────────────────┤
│ CONTATO / Rodapé (WhatsApp em destaque)      │
└─────────────────────────────────────────────┘
```

- **Ordem atualizada (2026-12-27):** "Sobre" comes before "Álbuns", per the photographer's request.
- **Seta no Hero:** combate a ilusão de que a página terminou.
- **Menu:** "Projetos" passa a apontar para os Álbuns. O Instagram fica acessível pelo link social no rodapé; a seção duplicada de trabalhos recentes foi removida da home.

### 4.2 Card do álbum

- A capa vem do `coverPhotoUrl` da API.
- O título usa o nome informado no comando `/shoot`, exposto pela API como título público do álbum. Abaixo vão a data (`createdAt`) e a quantidade de fotos.
- O card inteiro é clicável e leva a `/albums/{id}`.

### 4.3 Página do álbum (`/albums/:id`)

- Fotos em grade, cada uma abrindo com zoom (`react-photo-view`, como na galeria atual).
- Botão "Voltar aos álbuns".
- **Chamada no fim do álbum:** "Gostou deste trabalho? Fale comigo no WhatsApp". É o momento em que o visitante está mais convencido. Usa o link `wa.me` que já está no rodapé.
- Um álbum inexistente ou oculto (404 da API) mostra a mensagem "Álbum não encontrado" e um link para a home.

### 4.4 Página com todos os álbuns (`/albums`)

- A mesma grade de cards, com todos os álbuns. A API já devolve do mais recente para o mais antigo.

### 4.5 Velocidade e celular

- **Miniaturas (decidido e feito na Onda 4):** a capa e a grade usam a miniatura (até 600 px) e o zoom usa a versão de exibição (até 2048 px, JPEG qualidade 85). **A original nunca é guardada nem servida.** Os metadados pessoais (EXIF, GPS) são removidos no upload.
- `loading="lazy"` em todas as imagens, como a galeria atual já faz.
- Resolver os TODOs de CSS do Hero e da Galeria. A grade passa a ter 1 coluna no celular, 2 no tablet e 3 no desktop.

### 4.6 Confiança e contato

- **WhatsApp mais visível:** no menu ("Contato") e no fim de cada álbum, além do rodapé.
- **Depoimentos:** seção futura com 3 a 5 depoimentos reais. Precisa de conteúdo da fotógrafa.
- **Sobre:** trocar as fotos do Unsplash e o texto genérico por conteúdo real (pendência da Onda 1).

### 4.7 SEO básico

- `<html lang="pt-BR">` e um `<title>` como "Syella Pinheiro — Fotografia de Casamentos, Aniversários e Infantil".
- `meta description` com o que a fotógrafa faz e a cidade ou região atendida (a confirmar com ela).
- Imagem de compartilhamento (`og:image`) para quando o link for enviado no WhatsApp ou no Instagram.
- `alt` descritivo nas fotos (por exemplo, "Foto do Álbum 12"), sem nomes de clientes.

---

## 5. O que entra em cada onda

| Item | Onda |
|---|---|
| Seção de álbuns na home, depois de Sobre, com os 6 mais recentes | 4 ✅ |
| Página `/albums` e página `/albums/:id` com grade e zoom | 4 ✅ |
| Chamada para o WhatsApp no fim do álbum e "Contato" no menu | 4 ✅ |
| Seta no Hero e ajustes de celular (TODOs de CSS) | 4 ✅ |
| SEO básico (título, idioma, descrição); `og:image` aguarda foto real (C1) | 4 ✅ (parcial) |
| Miniaturas para capas e grade, sem original e sem metadados | 4 ✅ |
| Conteúdo real no Sobre | 1 (pendente, depende da fotógrafa) |
| Depoimentos | Futuro (depende de conteúdo) |
| Medição (analytics) | 6 |

---

## 6. Como medir se funcionou

Depois de publicar (Onda 6), adicionar uma ferramenta de analytics simples e que respeite a privacidade, como Plausible, Umami ou o GA4, e acompanhar:

- **Taxa de saída imediata da home:** quantos saem sem rolar a página nem clicar.
- **Cliques nos cards de álbum:** quantos visitantes abrem pelo menos um álbum.
- **Cliques no WhatsApp:** contar quantas vezes o link `wa.me` é clicado e de onde (rodapé, menu ou fim do álbum).
- **Origem do tráfego:** Instagram, Google ou link direto.

Com esses números dá para testar variações, como a ordem das seções ou 6 contra 9 álbuns na home, em vez de depender só de opinião.

---

## Fontes

- Nielsen Norman Group: [Scrolling and Attention](https://www.nngroup.com/articles/scrolling-and-attention/) · [Scrolling and Attention (2010)](https://www.nngroup.com/alertbox/scrolling-attention.html) · [The Fold Manifesto](https://nngroup.com/articles/page-fold-manifesto) · [Information Foraging](https://www.nngroup.com/videos/scrolling-information-foraging/)
- [University of St Andrews: Scrolling and the illusion of completeness](https://digitalcommunications.wp.st-andrews.ac.uk/2020/09/21/scrolling-and-the-illusion-of-completeness/)
- [YaleSites: Better alternatives to carousels](https://yalesites.yale.edu/community/requests/better-alternatives-to-carousels-how-yalesites-prioritizes-user-experience) · [Adobe: XD Essentials, Carousels](https://blog.adobe.com/en/publish/2017/04/10/xd-essentials-carousels)
- [PhotoShelter: Photographer's homepage checklist](https://go.photoshelter.com/photographers/blog/the-photographers-checklist-for-designing-an-outstanding-homepage/)
- Fstoppers: [13 Signs Your Photography Website Is Costing You Clients](https://fstoppers.com/business/13-signs-your-photography-website-costing-clients-900709) · [The Real Reason Most Photography Websites Fail](https://fstoppers.com/education/real-reason-most-photography-websites-fail-904857)
- [Format: What should a photographer's website include](https://www.format.com/magazine/resources/photography/photography-website-checklist)
- [Zenfolio: How to build a wedding portfolio website](https://zenfolio.com/wedding-photography/how-to-build-portfolio-website/)
- [Pixpa: Wedding photographer websites](https://www.pixpa.com/blog/wedding-photographer-websites)
- [Avoxan: Wedding photographer teardown](https://avoxan.pages.dev/blog/wedding-photographer-teardown)
- [DreamHost: Photography website examples](https://www.dreamhost.com/blog/photography-website-examples/)
