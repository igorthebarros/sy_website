# Perguntas em aberto para a fotógrafa

> **Criado em:** 2026-12-21 (Onda 4)
> **Atualizado em:** 2026-12-29
> **Objetivo:** reunir decisões e conteúdo ainda pendentes da fotógrafa. A Onda 4 foi concluída; os itens resolvidos são registrados em "Respondidas".
> **Regra:** atualize a lista quando uma decisão for confirmada e mova o item para "Respondidas", incluindo a data.

**Status:** ⏳ aguardando resposta · ✅ respondida · 🟡 parcialmente respondida · ➖ não se aplica mais

---

## Conteúdo do site

| # | Pergunta | Por que importa | Onde entra | Provisório até a resposta | Status |
|---|---|---|---|---|---|
| C1 | A foto atual do Hero também está aprovada para a **imagem de compartilhamento** (`og:image`)? | O Hero agora usa `syella-landing.jpeg`; a imagem de compartilhamento continua sem configuração até a escolha da foto e a definição do domínio de produção. | `index.html` | Sem `og:image`; validar se a foto do Hero pode ser reutilizada e informar o domínio público. | 🟡 |
| C2 | Ela atende fora de **Curitiba** ou viaja para outras cidades/regiões? | O site já informa Curitiba; confirmar a área de atendimento evita limitar ou prometer cobertura incorretamente. | `meta description` em `index.html` | A descrição informa Curitiba; cobertura além da cidade não foi confirmada. | 🟡 |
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
| C3 | Texto e fotos reais para a seção Sobre | A seção foi atualizada com retrato da fotógrafa e texto em português sobre mulheres em todas as fases da vida e famílias. | 2026-12-29 |
