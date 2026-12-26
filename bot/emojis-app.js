// Sobe os icones do player como "application emojis" do bot.
//
// Um emoji de aplicacao pertence ao bot, nao a um servidor: ele pode usar em
// qualquer lugar, sem precisar que alguem adicione nada. Sao ate 2000, e a
// subida e uma vez so — nas proximas vezes so conferimos quais ja existem.
//
// Se a subida falhar (rede, permissao, versao de API), o player volta aos
// emojis do teclado. Botao feio e melhor que botao que nao aparece.

import { readFile, writeFile } from 'node:fs/promises';
import { ICONES, desenhar, VERSAO_ICONES } from './gerar-emojis.js';
import { arquivoDeDados } from './dados.js';
import { t } from './idioma.js';

// Qual versao dos desenhos ja esta la em cima. Um arquivo e suficiente: a
// aplicacao do Discord nao guarda metadado nenhum junto com o emoji.
//
// Fica na pasta de dados do usuario, nao na do codigo: instalado em
// Arquivos de Programas, o bot nao tem permissao de escrever ao lado de si
// mesmo, e sem o marcador ele apagaria e subiria os emojis a cada abertura.
const MARCA = arquivoDeDados('.icones-versao');

// Instalacoes antigas deixaram o marcador junto do codigo. Se ele estiver
// la, vale: nao vamos ressubir onze emojis por causa de uma mudanca de
// endereco.
const MARCA_ANTIGA = '.icones-versao';

async function versaoNoAr() {
  for (const onde of [MARCA, MARCA_ANTIGA]) {
    try {
      const lido = Number(await readFile(onde, 'utf8'));
      if (lido) return lido;
    } catch {
      // proximo lugar
    }
  }

  return 0;
}

/** @type {Map<string, {id: string, name: string}>} */
const tabela = new Map();

/** O emoji pronto para `setEmoji`, ou null se nao subiu. */
export function emoji(nome) {
  return tabela.get(nome) ?? null;
}

export async function garantirEmojis(client) {
  try {
    const existentes = await client.application.emojis.fetch();
    const desatualizado = (await versaoNoAr()) < VERSAO_ICONES;

    for (const e of existentes.values()) {
      if (!(e.name in ICONES)) continue;

      // Desenho mudou: o jeito de atualizar um emoji de aplicacao e apagar
      // e subir de novo — a API nao troca a imagem de um que ja existe.
      if (desatualizado) {
        await client.application.emojis.delete(e.id).catch(() => {});
        continue;
      }

      tabela.set(e.name, { id: e.id, name: e.name });
    }

    const faltando = Object.keys(ICONES).filter((nome) => !tabela.has(nome));

    for (const nome of faltando) {
      const [geometria, cor] = ICONES[nome];

      const criado = await client.application.emojis.create({
        name: nome,
        attachment: await desenhar(geometria, cor),
      });

      tabela.set(nome, { id: criado.id, name: criado.name });
    }

    if (faltando.length) {
      console.log(t('Subi {0} ícones do player (v{1}).', faltando.length, VERSAO_ICONES));

      // O marcador e conforto, nao requisito: sem ele a proxima abertura
      // ressobe os icones. Nao vale derrubar o resto por causa dele.
      try {
        await writeFile(MARCA, String(VERSAO_ICONES));
      } catch (e) {
        console.log(t('Não gravei o marcador dos ícones ({0}).', e.message));
      }
    }

    return tabela.size;
  } catch (e) {
    console.log(t('Não subi os ícones do player ({0}). Uso os do teclado.', e.message));
    return 0;
  }
}
