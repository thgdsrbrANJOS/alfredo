// De onde vem a musica.
//
// YouTube, SoundCloud, Bandcamp, Twitch, link direto de mp3... tudo que o
// yt-dlp suporta (sao cerca de 1800 sites) funciona colando o link.
//
// Spotify e um caso a parte: o audio deles e criptografado e os Termos de Uso
// proibem baixar. O que da para fazer, e o que todo bot de musica faz, e usar a
// API oficial so para LER os nomes das faixas e depois tocar cada uma pelo
// YouTube. Precisa de credenciais gratuitas (veja o README).

import { spawn } from 'node:child_process';
import { writeFileSync, mkdirSync, readdirSync, statSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { t, ACCEPT_LANGUAGE } from './idioma.js';

// ------------------------------------------------------- dados ja extraidos
//
// O que faz uma musica demorar a comecar nao e baixar o audio: e o yt-dlp
// descobrir de onde baixar (abrir a pagina, resolver os desafios do player).
// Medido aqui: uns 10 segundos do pedido ao primeiro som. Guardando o JSON
// dessa descoberta e devolvendo-o com --load-info-json, o mesmo audio sai em
// 2 segundos — e o volume e o salto na barra, que refazem o cano, tambem.
//
// Os enderecos dentro do JSON vencem em umas 6 horas; usamos ate 4.

const PASTA_INFO = join(tmpdir(), 'alfredo-info');
const VALIDADE_INFO_MS = 4 * 60 * 60 * 1000;

/** Apaga o que ja venceu, nosso ou de sessoes anteriores. */
function varrerInfosVelhas() {
  try {
    const limite = Date.now() - VALIDADE_INFO_MS - 60 * 60 * 1000;
    for (const nome of readdirSync(PASTA_INFO)) {
      const arquivo = join(PASTA_INFO, nome);
      try {
        if (statSync(arquivo).mtimeMs < limite) rmSync(arquivo, { force: true });
      } catch {
        // em uso ou ja apagado
      }
    }
  } catch {
    // pasta ainda nao existe
  }
}

varrerInfosVelhas();

let infosGuardadas = 0;

function guardarInfo(json, faixa) {
  try {
    mkdirSync(PASTA_INFO, { recursive: true });
    const arquivo = join(PASTA_INFO, `${Date.now()}-${Math.random().toString(36).slice(2, 8)}.json`);
    writeFileSync(arquivo, json);
    faixa.info = { arquivo, em: Date.now() };
    if (++infosGuardadas % 50 === 0) varrerInfosVelhas();
  } catch {
    // sem o arquivo a faixa toca do jeito lento, e so
  }
}

/** O JSON guardado da faixa, se ainda valer. */
export function infoFresca(faixa) {
  return faixa?.info && Date.now() - faixa.info.em < VALIDADE_INFO_MS ? faixa.info.arquivo : null;
}

/** Joga fora o JSON da faixa (venceu antes da hora, ou o YouTube recusou). */
export function esquecerInfo(faixa) {
  if (!faixa?.info) return;
  try {
    rmSync(faixa.info.arquivo, { force: true });
  } catch {
    // tanto faz
  }
  faixa.info = null;
}

const SEPARADOR = '\u001f';
// Teto de faixas por colecao. Ajustavel pelo .env (LIMITE_PLAYLIST).
export const LIMITE_PADRAO = Math.min(
  Math.max(Number(process.env.LIMITE_PLAYLIST) || 100, 1),
  1000,
);

/**
 * @typedef {Object} Faixa
 * @property {string}  titulo
 * @property {string|null} url       Link direto. Nulo quando ainda falta resolver.
 * @property {string|null} busca     Texto para procurar no YouTube (faixas do Spotify).
 * @property {number}  duracao       Em segundos. 0 = desconhecida.
 * @property {string}  fonte         'youtube', 'spotify', 'soundcloud'...
 * @property {string}  [pedidoPor]
 */

// ---------------------------------------------------------------- utilidades

function ehUrl(texto) {
  return /^https?:\/\//i.test(texto.trim());
}

function nomeDaFonte(url) {
  try {
    const host = new URL(url).hostname.replace(/^www\./, '');
    if (host.startsWith('music.youtube')) return 'music';
    if (host.includes('youtu')) return 'youtube';
    if (host.includes('spotify')) return 'spotify';
    if (host.includes('soundcloud')) return 'soundcloud';
    if (host.includes('bandcamp')) return 'bandcamp';
    return host;
  } catch {
    return 'youtube';
  }
}

/**
 * Listas que o YouTube inventa sozinho, e que ninguem pediu.
 *
 * Abrir um video pelo site costuma pendurar um "mix" no endereco
 * (list=RD..., start_radio=1). Sao sugestoes infinitas da casa, nao uma
 * playlist que alguem montou: enfileirar aquilo despeja dezenas de musicas
 * aleatorias de uma vez.
 *
 * RD = radio/mix, UL = enviados do canal, LM = curtidas, WL = ver depois.
 */
function listaAutomatica(url) {
  const lista = url.match(/[?&]list=([^&]+)/)?.[1] ?? '';
  return /[?&]start_radio=1/.test(url) || /^(RD|UL|LM|WL|LL)/.test(lista);
}

/** Um link de playlist, album ou set que a pessoa realmente pediu? */
function pareceColecao(url) {
  // Video com mix pendurado: vale o video, nao o mix.
  if (/[?&]v=/.test(url) && listaAutomatica(url)) return false;

  return (
    /[?&]list=/.test(url) ||
    /\/playlist\b/.test(url) ||
    /\/album\b/.test(url) ||
    /\/sets\//.test(url)
  );
}

// ------------------------------------------------------------------- yt-dlp

/**
 * O que toda chamada ao yt-dlp leva.
 *
 * --js-runtimes: o YouTube agora exige resolver um desafio em JavaScript, e
 * o yt-dlp só procura o deno sozinho — que o instalador não põe na máquina.
 * O Node que roda este bot serve igual; sem isto, numa máquina sem deno, a
 * extração cai no modo obsoleto e perde formatos (ou falha de vez). O deno,
 * se existir, continua tendo a preferência.
 */
export function argsBaseYtdlp() {
  return [
    '--js-runtimes',
    `node:${process.execPath}`,
    ...(process.env.COOKIES_FROM_BROWSER
      ? ['--cookies-from-browser', process.env.COOKIES_FROM_BROWSER]
      : []),
  ];
}

function rodarYtdlp(args) {
  return new Promise((resolve, reject) => {
    // --encoding UTF-8: sem isto o yt-dlp escreve na pagina de codigo do
    // console (cp1252 por aqui) e todo acento chega quebrado — "Maria Gadu"
    // virava "Maria Gad?". PYTHONIOENCODING nao resolve: o yt-dlp do winget
    // e um executavel empacotado e reconfigura a saida por conta propria.
    const proc = spawn('yt-dlp', ['--encoding', 'UTF-8', ...argsBaseYtdlp(), ...args], {
      windowsHide: true,
    });

    let saida = '';
    let erro = '';

    // setEncoding, e nao `saida += buffer`: um caractere de dois bytes pode
    // caia no meio de dois pedacos, e a concatenacao ingenua o estraga.
    proc.stdout.setEncoding('utf8');
    proc.stderr.setEncoding('utf8');

    proc.stdout.on('data', (d) => (saida += d));
    proc.stderr.on('data', (d) => (erro += d));
    proc.on('error', () =>
      reject(new Error(t('yt-dlp não encontrado. Instale e deixe no PATH.'))),
    );
    proc.on('close', (code) => {
      if (code !== 0 && !saida.trim()) {
        return reject(new Error(erro.trim().slice(-300) || t('não achei nada')));
      }
      resolve(saida.trim());
    });
  });
}

function linhaParaFaixa(linha, fonte) {
  const [titulo, url, duracao] = linha.split(SEPARADOR);
  if (!titulo || !url) return null;
  return {
    titulo: titulo === 'NA' ? url : titulo,
    url,
    busca: null,
    duracao: Number(duracao) > 0 ? Number(duracao) : 0,
    fonte,
  };
}

/**
 * Uma faixa so, com metadados completos — e o JSON inteiro da extracao
 * guardado, para o audio comecar rapido depois.
 */
async function umaFaixa(alvo, extras = []) {
  const saida = await rodarYtdlp([...extras, '--no-warnings', '-j', '--', alvo]);

  const linha = saida.split(/\r?\n/).find((l) => l.startsWith('{'));
  let dados = null;
  try {
    dados = linha ? JSON.parse(linha) : null;
  } catch {
    dados = null;
  }

  const url = dados?.webpage_url || dados?.original_url;
  if (!url) throw new Error(t('não achei nada'));

  const faixa = {
    titulo: dados.title || url,
    url,
    busca: null,
    duracao: Number(dados.duration) > 0 ? Math.round(Number(dados.duration)) : 0,
    fonte: nomeDaFonte(url),
  };

  guardarInfo(linha, faixa);
  return faixa;
}

/**
 * Lista uma colecao sem abrir cada item: muito mais rapido, mas a duracao
 * nem sempre vem. Melhor uma playlist de 80 musicas entrar em 2 segundos sem
 * os tempos do que em 3 minutos com eles.
 */
async function colecao(url, limite) {
  const saida = await rodarYtdlp([
    '--flat-playlist',
    '--no-warnings',
    '--playlist-items',
    `1:${limite}`,
    '--print',
    `%(title)s${SEPARADOR}%(url)s${SEPARADOR}%(duration)s`,
    '--',
    url,
  ]);

  const fonte = nomeDaFonte(url);
  return saida
    .split(/\r?\n/)
    .map((l) => linhaParaFaixa(l, fonte))
    .filter(Boolean);
}

// ------------------------------------------------------------------ Spotify
//
// Sem chave, sem cadastro, sem Premium.
//
// Ate fevereiro de 2026 este bloco usava a Web API oficial com Client
// Credentials. Nao usa mais, e nao foi escolha nossa: no changelog daquele
// mes o "Get Playlist" passou a devolver "only an items object for the
// user's playlist, other playlists will only provide metadata (not the
// contents of the playlist)". Ou seja, com chave e tudo, pedir uma playlist
// que nao e sua devolve o nome e a capa — nunca as faixas. Some-se a isso
// que a conta precisa de Premium e que um app novo tem um Client ID so.
// Para o que queremos aqui, a API virou um caminho que nao chega.
//
// O que usamos no lugar: a pagina do player embutido, a mesma que qualquer
// site carrega quando coloca um Spotify numa postagem. Ela e publica, nao
// pede nada, e traz um JSON com a lista inteira de faixas. Dela so lemos
// titulo, artista e duracao — audio nenhum sai do Spotify, nem poderia: o
// deles e criptografado. Cada faixa vira uma busca no YouTube, que e o que
// sempre foi.
//
// O preco de nao depender de API e depender de pagina: se o Spotify mudar o
// formato dela, isto quebra. Por isso a falha e explicita, com instrucao do
// que fazer, em vez de uma lista vazia.

const AGENTE =
  `Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36`;

/** O JSON que o Next.js deixa na pagina do embed. */
async function entidadeDoSpotify(tipo, id) {
  const endereco = `https://open.spotify.com/embed/${tipo}/${id}`;

  const resposta = await fetch(endereco, {
    headers: { 'User-Agent': AGENTE, 'Accept-Language': ACCEPT_LANGUAGE },
  });

  if (resposta.status === 404) {
    throw new Error(t('Não achei isso no Spotify. O link é público?'));
  }
  if (!resposta.ok) {
    throw new Error(t('O Spotify respondeu {0}.', resposta.status));
  }

  const html = await resposta.text();
  const achou = html.match(
    /<script id="__NEXT_DATA__" type="application\/json">([\s\S]*?)<\/script>/,
  );

  if (!achou) {
    throw new Error(
      t('O Spotify mudou o formato da página do player e eu não consegui ler a lista. Por enquanto, mande o link do YouTube ou procure pelo nome.'),
    );
  }

  const entidade = JSON.parse(achou[1])?.props?.pageProps?.state?.data?.entity;

  // Id que nao existe nao devolve 404: devolve a pagina do player vazia.
  if (!entidade) {
    throw new Error(
      t('Não achei isso no Spotify. Confira o link, e veja se o conteúdo é público — playlist privada não dá para ler de fora.'),
    );
  }

  return entidade;
}

/**
 * O Spotify separa artistas com espaco duro, que vira caixinha no Discord e
 * atrapalha a busca no YouTube.
 */
function limpar(texto) {
  return String(texto ?? '')
    .replace(/ /g, ' ')
    .replace(/\s+/g, ' ')
    .trim();
}

/** Uma faixa do Spotify vira uma busca no YouTube, resolvida so na hora de tocar. */
function faixaDoSpotify(titulo, artistas, duracaoMs) {
  const nome = limpar(titulo);
  if (!nome) return null;

  const quem = limpar(artistas);
  const procurar = quem ? `${quem} - ${nome}` : nome;

  return {
    titulo: procurar,
    url: null,
    busca: procurar,
    duracao: duracaoMs ? Math.round(duracaoMs / 1000) : 0,
    fonte: 'spotify',
  };
}

async function doSpotify(url, limite) {
  const casa = url.match(/spotify\.com\/(?:intl-[a-z-]+\/)?(track|album|playlist)\/([A-Za-z0-9]+)/);

  if (!casa) {
    throw new Error(t('Link do Spotify não reconhecido. Use link de música, álbum ou playlist.'));
  }

  const [, tipo, id] = casa;
  const entidade = await entidadeDoSpotify(tipo, id);

  if (tipo === 'track') {
    const faixa = faixaDoSpotify(
      entidade.name ?? entidade.title,
      (entidade.artists || []).map((a) => a.name).join(', ') || entidade.subtitle,
      entidade.duration,
    );

    if (!faixa) throw new Error(t('Essa faixa do Spotify veio sem título.'));

    return { faixas: [faixa], nomeColecao: null };
  }

  const lista = entidade.trackList || [];

  if (!lista.length) {
    throw new Error(
      t('Essa coleção veio vazia. Playlist privada ou só para convidados não dá para ler de fora.'),
    );
  }

  const faixas = lista
    .slice(0, limite)
    .map((item) => faixaDoSpotify(item.title, item.subtitle, item.duration))
    .filter(Boolean);

  return { faixas, nomeColecao: limpar(entidade.name) || null };
}

// -------------------------------------------------------------------- porta

/**
 * Transforma o que o usuario escreveu em uma lista de faixas.
 * @param {string} entrada Texto de busca ou link.
 * @param {number} limite  Teto de faixas de uma colecao.
 * @returns {Promise<{faixas: Faixa[], nomeColecao: string|null, cortada: boolean}>}
 */
/**
 * Procura varios resultados no YouTube, para o usuario escolher em vez de
 * engolir o primeiro. Usa --flat-playlist: pegar os metadados completos de
 * oito videos levaria uns dez segundos, e aqui so precisamos de titulo,
 * link, duracao e canal.
 *
 * @param {string} texto
 * @param {number} quantos
 * @returns {Promise<Faixa[]>}
 */
/**
 * O mesmo, mas no YouTube Music.
 *
 * Vale o desvio porque o YouTube comum devolve o que as pessoas postaram —
 * playback, reupload, corte de live —, enquanto o Music devolve musica
 * catalogada. O filtro na URL (`sp=`) e o "Somente musicas" da propria
 * pagina deles; sem ele voltam artistas e albuns misturados.
 *
 * O preco: a busca do Music nao traz duracao nem canal, so titulo e link.
 * Entao vem a segunda chamada, que monta uma playlist temporaria com os
 * ids achados e le os dados de todos de uma vez — tres a quatro segundos
 * para a lista inteira, em vez de um por video.
 *
 * @param {string} texto
 * @param {number} quantos
 * @returns {Promise<Faixa[]>}
 */
async function buscarNoMusic(texto, quantos, completo = true) {
  const SO_MUSICAS = 'EgWKAQIIAWoKEAoQCRADEAQQBQ%3D%3D';
  const endereco =
    `https://music.youtube.com/search?q=${encodeURIComponent(texto)}&sp=${SO_MUSICAS}`;

  const saida = await rodarYtdlp([
    '--flat-playlist',
    '--no-warnings',
    '--playlist-end',
    String(quantos),
    '--print',
    `%(title)s${SEPARADOR}%(url)s`,
    '--',
    endereco,
  ]);

  /** @type {Map<string, Faixa>} */
  const porId = new Map();

  for (const linha of saida.split(/\r?\n/)) {
    const [titulo, url] = linha.split(SEPARADOR);
    if (!titulo || !url) continue;

    // Artistas e albuns aparecem como /browse/: ficam de fora, nao sao
    // faixa nenhuma.
    const id = url.match(/[?&]v=([A-Za-z0-9_-]{11})/)?.[1];
    if (!id) continue;

    // O link fica no music.youtube.com: o yt-dlp toca igual, e quem pedir
    // esta faixa pelo painel leva junto a etiqueta de "YouTube Music".
    porId.set(id, {
      titulo: titulo === 'NA' ? id : titulo,
      url: `https://music.youtube.com/watch?v=${id}`,
      busca: null,
      duracao: 0,
      fonte: 'music',
      canal: null,
    });
  }

  if (porId.size === 0) return [];

  // A segunda chamada (duração e canal) dobrava a espera da lista. O painel
  // mostra os títulos já e pede os detalhes depois; o resto (Discord) espera
  // os dois juntos, como antes.
  if (completo) {
    const extras = await detalharVideos([...porId.keys()]);
    for (const [id, d] of extras) Object.assign(porId.get(id) ?? {}, d);
  }

  return [...porId.values()];
}

/**
 * Duração e canal de vários vídeos numa chamada só. Sem rede, volta vazio:
 * título e link já bastam para escolher e enfileirar.
 * @param {string[]} ids
 * @returns {Promise<Map<string, {duracao?: number, canal?: string}>>}
 */
export async function detalharVideos(ids) {
  const limpos = ids.filter((id) => /^[A-Za-z0-9_-]{11}$/.test(id)).slice(0, 25);
  const mapa = new Map();
  if (!limpos.length) return mapa;

  try {
    const detalhes = await rodarYtdlp([
      '--flat-playlist',
      '--no-warnings',
      '--print',
      `%(id)s${SEPARADOR}%(duration)s${SEPARADOR}%(uploader)s`,
      '--',
      `https://www.youtube.com/watch_videos?video_ids=${limpos.join(',')}`,
    ]);

    for (const linha of detalhes.split(/\r?\n/)) {
      const [id, duracao, canal] = linha.split(SEPARADOR);
      if (!id) continue;
      const d = {};
      if (Number(duracao) > 0) d.duracao = Number(duracao);
      if (canal && canal !== 'NA') d.canal = canal;
      mapa.set(id, d);
    }
  } catch {
    // Sem detalhes a lista ainda serve.
  }

  return mapa;
}

/**
 * Procura em uma das fontes que o painel oferece.
 * @param {'youtube'|'music'} fonte
 */
export function buscarNaFonte(fonte, texto, quantos = 8, completo = true) {
  const teto = Math.max(1, Math.min(25, quantos));

  return fonte === 'music' ? buscarNoMusic(texto, teto, completo) : buscarVarias(texto, teto);
}

export async function buscarVarias(texto, quantos = 8) {
  const saida = await rodarYtdlp([
    '--flat-playlist',
    '--no-warnings',
    '--print',
    `%(title)s${SEPARADOR}%(url)s${SEPARADOR}%(duration)s${SEPARADOR}%(uploader)s`,
    '--',
    `ytsearch${Math.max(1, Math.min(25, quantos))}:${texto}`,
  ]);

  const faixas = [];

  for (const linha of saida.split(/\r?\n/)) {
    const [titulo, url, duracao, canal] = linha.split(SEPARADOR);
    if (!titulo || !url) continue;

    faixas.push({
      titulo: titulo === 'NA' ? url : titulo,
      url,
      busca: null,
      duracao: Number(duracao) > 0 ? Number(duracao) : 0,
      fonte: 'youtube',
      canal: canal && canal !== 'NA' ? canal : null,
    });
  }

  return faixas;
}

export async function resolverPedido(entrada, limite = LIMITE_PADRAO) {
  const texto = entrada.trim();

  if (!ehUrl(texto)) {
    const faixa = await umaFaixa(`ytsearch1:${texto}`, ['--no-playlist']);
    return { faixas: [faixa], nomeColecao: null, cortada: false };
  }

  if (/spotify\.com/.test(texto)) {
    const { faixas, nomeColecao } = await doSpotify(texto, limite);
    if (!faixas.length) throw new Error(t('Essa coleção do Spotify veio vazia.'));
    return { faixas, nomeColecao, cortada: faixas.length >= limite };
  }

  if (pareceColecao(texto)) {
    const faixas = await colecao(texto, limite);
    if (!faixas.length) throw new Error(t('Não consegui ler essa playlist.'));
    return { faixas, nomeColecao: null, cortada: faixas.length >= limite };
  }

  const faixa = await umaFaixa(texto, ['--no-playlist']);

  // O yt-dlp devolve o endereco do www.youtube.com mesmo para um link do
  // Music; a etiqueta segue o que a pessoa colou.
  if (nomeDaFonte(texto) === 'music') faixa.fonte = 'music';

  return { faixas: [faixa], nomeColecao: null, cortada: false };
}

/**
 * Faixas do Spotify chegam sem link: so o nome. Procurar as 80 de uma vez
 * demoraria minutos, entao cada uma e resolvida no momento de tocar.
 * @param {Faixa} faixa
 */
export function garantirUrl(faixa) {
  return faixa.url ? Promise.resolve(faixa) : preparar(faixa);
}

/**
 * Deixa a faixa pronta para tocar: com link (as do Spotify chegam so com o
 * nome) e com o JSON da extracao guardado. Chamar duas vezes nao extrai duas
 * vezes: a segunda espera a primeira.
 * @param {Faixa} faixa
 */
export function preparar(faixa) {
  if (infoFresca(faixa)) return Promise.resolve(faixa);
  if (faixa._preparo) return faixa._preparo;

  const alvo = faixa.url ?? `ytsearch1:${faixa.busca}`;

  const promessa = umaFaixa(alvo, ['--no-playlist'])
    .then((achada) => {
      if (!faixa.url) faixa.url = achada.url;
      if (!faixa.duracao) faixa.duracao = achada.duracao;
      faixa.info = achada.info ?? null;
      return faixa;
    })
    .finally(() => {
      if (faixa._preparo === promessa) faixa._preparo = null;
    });

  // Ninguem esperando e ela falhou: nao vira "Promise rejeitada" no console.
  promessa.catch(() => {});
  faixa._preparo = promessa;
  return promessa;
}
