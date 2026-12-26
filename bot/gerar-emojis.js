// Desenha os icones dos botoes do player e os salva em emojis/.
//
//   node gerar-emojis.js
//
// Por que icones proprios em vez dos emojis do teclado (⏮️ ⏸️ ⏭️): os do
// sistema vem coloridos, com estilo de cada plataforma, e dentro de um botao
// parecem figurinhas grudadas. Estes sao os mesmos vetores do painel do
// Windows, entao o bot e o programa falam a mesma lingua visual.
//
// A cor padrao nao e branca de proposito: branco some no tema claro do
// Discord. O azul do Alfredo tem contraste nos dois temas. As excecoes sao
// os icones que ficam sobre botoes ja coloridos.
import { mkdir, writeFile } from 'node:fs/promises';

// O sharp e carregado so na hora de desenhar, e nao no topo do arquivo: se
// ele faltar (instalacao que pulou as dependencias, ou binario nativo que
// nao abriu), o bot liga do mesmo jeito e o player usa os emojis do teclado.
let sharpCarregado = null;
async function sharp(...args) {
  sharpCarregado ??= (await import('sharp')).default;
  return sharpCarregado(...args);
}

const LADO = 128;

/**
 * Suba este numero sempre que mudar um desenho ou uma cor.
 *
 * Os emojis ja subidos ficam guardados na aplicacao do Discord; sem uma
 * versao, o bot veria que todos existem e nunca atualizaria nada.
 */
export const VERSAO_ICONES = 2;

const AZUL = '#4C8DFF';

// Dois icones moram em botoes ja coloridos: o de parar no vermelho e o de
// tocar no verde. Desenhados em azul eles sumiam no fundo — e o botao
// vermelho aparecia vazio no chat. Nesses dois, branco.
const BRANCO = '#FFFFFF';

// Mesmas geometrias do painel em C#, na grade de 24x24.
export const ICONES = {
  alfredo_anterior: ['M6,5 H9 V19 H6 Z M19,5 L9.6,12 L19,19 Z', AZUL],
  alfredo_proxima: ['M15,5 H18 V19 H15 Z M5,5 L14.4,12 L5,19 Z', AZUL],
  alfredo_tocar: ['M7.5,4.8 L19,12 L7.5,19.2 Z', BRANCO],
  alfredo_pausar: ['M6.5,5 H10 V19 H6.5 Z M14,5 H17.5 V19 H14 Z', AZUL],
  alfredo_parar: ['M6.5,6.5 H17.5 V17.5 H6.5 Z', BRANCO],

  alfredo_fila: [
    'M3,6 H15 V8 H3 Z M3,11 H15 V13 H3 Z M3,16 H11 V18 H3 Z ' +
      'M17,10 h2 v4.2 a2.6,2.6 0 1 1 -2,-2.5 Z',
    AZUL,
  ],

  // Duas setas que se cruzam, o desenho de sempre. Tentei inventar o meu e
  // saiu um borrao; este e o traçado classico do Material.
  alfredo_embaralhar: [
    'M10.59,9.17 L5.41,4 L4,5.41 l5.17,5.17 1.42,-1.41 Z ' +
      'M14.5,4 l2.04,2.04 L4,18.59 L5.41,20 L17.96,7.46 L20,9.5 V4 h-5.5 Z ' +
      'M14.83,13.41 l-1.41,1.41 2.72,2.72 L14.5,20 H20 v-5.5 l-2.04,2.04 -3.13,-3.13 Z',
    AZUL,
  ],

  alfredo_repetir: [
    'M7,5 H17 a3,3 0 0 1 3,3 v3 h-2 V8 a1,1 0 0 0 -1,-1 H7 V9.5 L3,6.5 L7,3.5 Z ' +
      'M17,19 H7 a3,3 0 0 1 -3,-3 v-3 h2 v3 a1,1 0 0 0 1,1 H17 V14.5 L21,17.5 L17,20.5 Z',
    AZUL,
  ],

  alfredo_repetir_uma: [
    'M7,5 H17 a3,3 0 0 1 3,3 v3 h-2 V8 a1,1 0 0 0 -1,-1 H7 V9.5 L3,6.5 L7,3.5 Z ' +
      'M17,19 H7 a3,3 0 0 1 -3,-3 v-3 h2 v3 a1,1 0 0 0 1,1 H17 V14.5 L21,17.5 L17,20.5 Z ' +
      'M11.4,9.4 h1.5 v5.2 h-1.5 V10.9 l-1.1,0.5 -0.4,-1.2 Z',
    AZUL,
  ],

  alfredo_volume_mais: [
    'M4,9.5 H7 L11,6 V18 L7,14.5 H4 Z M14,9 a4,4 0 0 1 0,6 V9 Z ' +
      'M17.5,7.5 h1.6 v2.7 h2.7 v1.6 h-2.7 v2.7 h-1.6 v-2.7 h-2.7 v-1.6 h2.7 Z',
    AZUL,
  ],

  alfredo_volume_menos: [
    'M4,9.5 H7 L11,6 V18 L7,14.5 H4 Z M14,9 a4,4 0 0 1 0,6 V9 Z ' +
      'M14.8,10.2 h6.9 v1.6 h-6.9 Z',
    AZUL,
  ],
};

export async function desenhar(geometria, cor) {
  // viewBox de 24 com um respiro de 2: o Discord recorta rente nas bordas.
  const svg =
    `<svg xmlns="http://www.w3.org/2000/svg" width="${LADO}" height="${LADO}" ` +
    `viewBox="-2 -2 28 28"><path d="${geometria}" fill="${cor}" ` +
    `fill-rule="evenodd"/></svg>`;

  return (await sharp(Buffer.from(svg))).png({ compressionLevel: 9 }).toBuffer();
}

/**
 * Grava os PNGs em disco, para conferir o desenho antes de subir.
 * O bot nao precisa deles: desenha na memoria e envia direto.
 */
export async function gravarEmDisco(pasta = 'emojis') {
  await mkdir(pasta, { recursive: true });

  for (const [nome, [geometria, cor]] of Object.entries(ICONES)) {
    await writeFile(`${pasta}/${nome}.png`, await desenhar(geometria, cor));
  }

  return Object.keys(ICONES).length;
}
