# Perguntas em aberto para a fotógrafa

> **Criado em:** 2026-12-21 (Onda 4)
> **Objetivo:** reunir tudo o que depende de conteúdo ou de decisão da fotógrafa. Nenhum item trava a implementação: o código usa um provisório marcado com `TODO(content)` até a resposta chegar.
> **Regra:** esta lista é atualizada a cada etapa até a fase de **testes** da Onda 4. Quando um item é respondido, registre a resposta e a data, e mova-o para "Respondidas".

**Status:** ⏳ aguardando resposta · ✅ respondida · ➖ não se aplica mais

---

## Conteúdo do site

| # | Pergunta | Por que importa | Onde entra | Provisório até a resposta | Status |
|---|---|---|---|---|---|
| C1 | Qual foto real usar no **Hero** (topo do site) e como **imagem de compartilhamento**, que aparece quando o link do site é enviado no WhatsApp ou no Instagram? | Hoje o Hero usa `sponge.png`, uma imagem provisória (meme), e não um trabalho dela. É a primeira coisa que um possível cliente vê. | Hero e `og:image` em `index.html` | O Hero mantém a imagem atual com `TODO(content)`. Sem imagem de compartilhamento. | ⏳ |
| C2 | Em que **cidade ou região** ela atende? Viaja para outros lugares? | Entra na descrição que aparece no Google. Quem procura "fotógrafa de casamento em [cidade]" precisa encontrá-la. | `meta description` em `index.html` | Descrição sem cidade, com `TODO(content)`. | ⏳ |
| C3 | **Texto e fotos reais** para a seção **Sobre**. | Hoje a seção usa fotos de exemplo (Unsplash) e um texto genérico em inglês, que menciona Curitiba (ver C2). É onde o cliente passa a confiar nela. | `About.tsx` | Conteúdo atual (pendência da Onda 1). | ⏳ |
| C4 | **Depoimentos** de 3 a 5 clientes, com nome (ou iniciais), tipo de evento e, se ela quiser, uma foto. Os clientes autorizam aparecer no site? | Prova social aumenta a confiança e os pedidos de orçamento. | Seção futura de depoimentos | Seção não existe ainda (fora da Onda 4). | ⏳ |
| C5 | Ela tem um **logo** ou monograma para usar como ícone do site (favicon) e, se quiser, no menu? | Hoje o site não tem ícone: o link apontava para um arquivo que não existe e foi removido. O ícone aparece na aba do navegador e nos favoritos. | `index.html` e menu | Sem ícone; o menu mostra "Syella Pinheiro" em texto. | ⏳ |

---

## Uso do bot e funcionamento do site

| # | Pergunta | Por que importa | Onde entra | Provisório até a resposta | Status |
|---|---|---|---|---|---|
| O1 | O **WhatsApp**, o **e-mail** e o **Instagram** do rodapé estão corretos e são os de atendimento a clientes? | O botão "Fale comigo no WhatsApp" no fim de cada álbum usa o mesmo número. Um número errado faz perder o contato. | Rodapé e chamada no fim do álbum | Usa os contatos atuais do rodapé. | ⏳ |
| O2 | Ela consegue exportar as fotos do portfólio com **até 20 MB cada** antes de enviar pelo Telegram? | O Telegram não deixa o bot baixar arquivos maiores que isso. Acima do limite, o bot responde pedindo uma versão menor. O site sempre mostra uma versão reduzida (até 2048 px), então exportar menor não piora o resultado. | Fluxo de envio no Telegram | O bot recusa arquivos acima de 20 MB com uma mensagem explicativa. | ⏳ |
| O3 | Quando enviar uma foto errada, ela precisa **apagar pelo próprio Telegram** (por exemplo, com um comando `/delete`)? | Hoje a remoção é manual: alguém apaga o registro no banco de dados. Se ela precisar fazer isso sozinha, vira uma tarefa nova. | Bot e API (futuro) | Remoção manual, documentada no PROJECT_DOCUMENTATION. | ⏳ |
| O4 | Os álbuns devem ser **organizados por categoria** (Casamentos, Aniversários, Infantil, como no Hero)? | O cliente costuma procurar o tipo de evento dele. Separar por categoria exige um jeito de marcar a categoria no `/shoot` e filtros no site. | Bot, banco e site (futuro) | Todos os álbuns numa grade só, do mais recente para o mais antigo. | ⏳ |

---

## Respondidas

| # | Pergunta | Resposta | Data |
|---|---|---|---|
| — | — | — | — |
