// O .env e opcional: o painel passa o token por variavel de ambiente. Mas
// quem roda o bot na mao gosta de ter um, e instalado em Arquivos de
// Programas ele nao cabe ao lado do codigo — vai para a pasta de dados.
import dotenv from 'dotenv';
import { arquivoDeDados } from './dados.js';
import * as historico from './historico.js';

dotenv.config({ path: ['.env', arquivoDeDados('.env')], quiet: true });
import { spawn } from 'node:child_process';
import { readFileSync } from 'node:fs';
import {
  Client,
  GatewayIntentBits,
  REST,
  Routes,
  SlashCommandBuilder,
  EmbedBuilder,
  MessageFlags,
} from 'discord.js';
import {
  joinVoiceChannel,
  createAudioPlayer,
  createAudioResource,
  StreamType,
  AudioPlayerStatus,
  getVoiceConnection,
  NoSubscriberBehavior,
  VoiceConnectionStatus,
  entersState,
} from '@discordjs/voice';

import { salvarNoEnv, idDoToken, linkDeConvite } from './env-file.js';
import {
  resolverPedido,
  buscarVarias,
  buscarNaFonte,
  detalharVideos,
  argsBaseYtdlp,
  preparar,
  infoFresca,
  esquecerInfo,
  LIMITE_PADRAO,
} from './fontes.js';
import { fala, manterPresenca, criarLimitador, ANO } from './persona.js';
import {
  COR,
  BOTOES,
  formatarDuracao,
  corpoDoPainel,
  atualizarPainel,
  aposentarPainel,
  adotarPainel,
  apagarOuDespedir,
  limparPlayersAntigos,
  montarEscolha,
  despedida,
  MENU_ESCOLHA,
  MENU_IR,
  BOTAO_CANCELAR_ESCOLHA,
  REPETICAO,
  VOLUME_MIN,
  VOLUME_MAX,
  VOLUME_PASSO,
} from './painel.js';
import { iniciarServidorStatus, PORTA } from './status.js';
import { garantirEmojis } from './emojis-app.js';
import { t } from './idioma.js';

const NOME = 'Alfredo';
// A versao vem do package.json, que o Publicar.ps1 mantem igual ao
// VERSION.txt da raiz. Um numero so para o bot, o painel e o instalador.
const VERSAO = JSON.parse(
  readFileSync(new URL('./package.json', import.meta.url), 'utf8'),
).version;
const TEMPO_OCIOSO_MS = 120_000; // sai do canal depois de 2 min sem servico
const RESULTADOS_DA_BUSCA = 8; // quantas opcoes a lista de escolha mostra
const ESCOLHA_EXPIRA_MS = 120_000;
const INICIADO_EM = Date.now();

// ============================================================ configuracao

const { TOKEN } = process.env;
let { CLIENT_ID, GUILD_ID } = process.env;

if (!TOKEN) {
  console.error(t('Faltando TOKEN. Rode primeiro:  npm run setup'));
  process.exit(1);
}

CLIENT_ID = CLIENT_ID || idDoToken(TOKEN);

if (!CLIENT_ID) {
  console.error(t('Token inválido. Rode de novo:  npm run setup'));
  process.exit(1);
}

let ownerId = process.env.OWNER_ID || null;

// Prefixo dos comandos de texto no chat. O painel manda o valor pela
// variavel de ambiente ao ligar, e pela API local quando voce troca com o
// bot ja no ar.
let prefixo = (process.env.PREFIXO || '!').trim() || '!';

// Comando por texto e opcional. Dois caminhos para a mesma coisa confundem
// mais do que ajudam, entao o padrao e so a barra; quem quiser `!play` liga
// no painel ou no .env com PREFIXO_LIGADO=1.
//
// A escolha tambem decide os intents, la embaixo: desligado, o bot nem pede
// para ler mensagem. Por isso, religar exige reiniciar o bot — o painel
// avisa quando for o caso.
let prefixoLigado = String(process.env.PREFIXO_LIGADO ?? '0').trim() === '1';

// ========================================================= quem pode mandar

function listaDeIds(valor) {
  return (valor || '')
    .split(/[,\s]+/)
    .map((s) => s.trim())
    .filter((s) => /^\d{17,20}$/.test(s));
}

// ACESSO define a politica:
//   todos  - qualquer pessoa do servidor (padrao: e uma casa, nao um cofre)
//   cargo  - so o dono, os listados e quem tiver um cargo de CARGOS_PERMITIDOS
//   dono   - so o dono e os listados em USUARIOS_PERMITIDOS
export const ACESSOS = ['todos', 'cargo', 'dono'];

let acesso = (process.env.ACESSO || 'todos').toLowerCase();
if (!ACESSOS.includes(acesso)) acesso = 'todos';

const USUARIOS_PERMITIDOS = new Set(
  [ownerId, ...listaDeIds(process.env.USUARIOS_PERMITIDOS)].filter(Boolean),
);
const CARGOS_PERMITIDOS = new Set(listaDeIds(process.env.CARGOS_PERMITIDOS));
const SERVIDORES_PERMITIDOS = new Set(
  [GUILD_ID, ...listaDeIds(process.env.SERVIDORES_PERMITIDOS)].filter(Boolean),
);

function servidorPermitido(guildId) {
  if (SERVIDORES_PERMITIDOS.size === 0) return true;
  return SERVIDORES_PERMITIDOS.has(guildId);
}

function podeMandar(interaction) {
  if (acesso === 'todos') return true;
  if (USUARIOS_PERMITIDOS.has(interaction.user.id)) return true;

  if (acesso === 'cargo' && interaction.member?.roles?.cache) {
    for (const cargoId of CARGOS_PERMITIDOS) {
      if (interaction.member.roles.cache.has(cargoId)) return true;
    }
  }
  return false;
}

/** Algumas coisas continuam so do dono, mesmo com a casa aberta. */
function ehDono(interaction) {
  return interaction.user.id === ownerId;
}

// =============================================================== estado

const filas = new Map();

function pegarFila(guildId) {
  let fila = filas.get(guildId);
  if (!fila) {
    fila = {
      faixas: [],
      historico: [],
      player: null,
      conexao: null,
      tocando: false,
      pausado: false,
      atual: null,
      audio: null,
      recurso: null,
      painel: null,
      canalTexto: null,
      canalVoz: null,
      timerSaida: null,
    };
    filas.set(guildId, fila);
  }
  return fila;
}

/** De que servidor e esta fila. */
function filaId(fila) {
  for (const [id, f] of filas) if (f === fila) return id;
  return null;
}

/** A casa so tem um servidor; este atalho serve ao painel em C#. */
function filaPrincipal() {
  const id = GUILD_ID || [...filas.keys()][0];
  return id ? pegarFila(id) : null;
}

function aviso(texto) {
  return new EmbedBuilder().setColor(COR).setDescription(texto);
}

/**
 * Recado que nao responde a ninguem — cumprimento, "nao achei, pulando",
 * "fui embora". Some sozinho depois de um tempo, para o canal nao virar um
 * mural de avisos. Resposta a comando de alguem nao passa por aqui: essa
 * fica.
 */
function avisoTemporario(canal, texto, duracaoMs = 60_000) {
  if (!canal) return;
  canal
    .send({ embeds: [aviso(texto)] })
    .then((m) => setTimeout(() => m.delete().catch(() => {}), duracaoMs).unref?.())
    .catch(() => {});
}

// ============================================================== audio

const argsCookies = argsBaseYtdlp();

/**
 * Abre o audio ja em Opus dentro de um container Ogg.
 *
 * O @discordjs/voice converteria sozinho, mas faz isso pelo prism-media, cujo
 * embrulho do ffmpeg quebra no Node 26 ("The _write() method is not
 * implemented"). Canalizando yt-dlp -> ffmpeg aqui, a biblioteca so desempacota
 * o Ogg: nada de transcodificar, nada de recodificar. Mais robusto e mais leve.
 */
/**
 * Abre o audio de uma URL: yt-dlp baixa, ffmpeg converte para Ogg/Opus.
 *
 * @param {string} url
 * @param {object} opcoes
 * @param {number} opcoes.volume  em porcentagem (100 = original)
 * @param {number} opcoes.de      segundo onde comecar, para retomar a faixa
 */
function abrirStream(url, { volume = 100, de = 0, info = null } = {}) {
  // Com o JSON da extracao guardado, o yt-dlp pula a parte demorada.
  const origem = info ? ['--load-info-json', info] : ['--', url];

  const ytdlp = spawn(
    'yt-dlp',
    [
      ...argsCookies,
      '-f', 'bestaudio[ext=webm]/bestaudio/best',
      '--no-playlist',
      '--quiet',
      '--no-warnings',
      '-o', '-',
      ...origem,
    ],
    { stdio: ['ignore', 'pipe', 'pipe'], windowsHide: true },
  );

  // O volume vai aqui, num filtro do ffmpeg, e NAO no inlineVolume do
  // @discordjs/voice. O inlineVolume poe a prism-media no caminho para
  // decodificar, ajustar e recodificar — e a prism quebra no Node 26 com
  // "The _write() method is not implemented", que foi o que parou a musica.
  const filtros = [];
  if (volume !== 100) filtros.push(`volume=${(volume / 100).toFixed(2)}`);

  const ffmpeg = spawn(
    'ffmpeg',
    [
      '-hide_banner',
      '-loglevel', 'error',
      // -ss depois do -i: busca por decodificacao. Num cano nao da para
      // pular bytes, entao o ffmpeg le e descarta ate o ponto — rapido o
      // bastante, e so acontece quando se mexe no volume no meio da musica.
      ...(de > 0 ? ['-ss', String(de)] : []),
      '-i', 'pipe:0',
      '-vn',
      ...(filtros.length ? ['-filter:a', filtros.join(',')] : []),
      '-c:a', 'libopus',
      '-b:a', '128k',
      '-ar', '48000',
      '-ac', '2',
      '-f', 'ogg',
      'pipe:1',
    ],
    { stdio: ['pipe', 'pipe', 'pipe'], windowsHide: true },
  );

  ytdlp.stdout.pipe(ffmpeg.stdin);

  // Quando um dos dois morre antes do outro o cano quebra. EPIPE aqui e normal
  // (acontece em todo /skip), entao nao vira ruido no console.
  const silenciar = (e) => {
    if (e && e.code !== 'EPIPE' && e.code !== 'ERR_STREAM_PREMATURE_CLOSE') {
      console.error(t('Erro no cano de áudio:'), e.message);
    }
  };

  ytdlp.stdout.on('error', silenciar);
  ffmpeg.stdin.on('error', silenciar);
  ytdlp.on('error', (e) => console.error(t('yt-dlp não rodou:'), e.message));
  ffmpeg.on('error', (e) => console.error(t('ffmpeg não rodou:'), e.message));

  let erroFfmpeg = '';
  ffmpeg.stderr.on('data', (d) => (erroFfmpeg += d));
  ffmpeg.on('close', (code) => {
    if (code !== 0 && code !== null && erroFfmpeg.trim()) {
      console.error('ffmpeg:', erroFfmpeg.trim().slice(-300));
    }
  });

  let erroYtdlp = '';
  ytdlp.stderr.on('data', (d) => (erroYtdlp += d));
  ytdlp.on('close', (code) => {
    if (code !== 0 && code !== null && erroYtdlp.trim()) {
      console.error('yt-dlp:', erroYtdlp.trim().slice(-300));
    }
  });

  return {
    saida: ffmpeg.stdout,
    /** O yt-dlp reclamou de verdade: video indisponivel, bloqueado, removido. */
    falhou: () => /ERROR/i.test(erroYtdlp),
    usouInfo: Boolean(info),
    encerrar() {
      for (const proc of [ytdlp, ffmpeg]) {
        if (proc && !proc.killed) proc.kill();
      }
    },
  };
}

// ============================================================= tocador

async function tocarProxima(guildId, canalTexto) {
  const fila = pegarFila(guildId);
  if (canalTexto) fila.canalTexto = canalTexto;

  const velho = fila.audio;
  if (velho) {
    velho.encerrar();
    fila.audio = null;
  }

  const acabou = fila.atual;

  // Faixa que morreu no primeiro instante, com o yt-dlp reclamando: video
  // removido, privado, bloqueado na regiao. Quem pediu fica sabendo, em vez
  // de ver a fila andar sozinha sem explicacao.
  let falhou =
    acabou && velho?.falhou?.() && (fila.recurso?.playbackDuration ?? 0) < 3000;

  // Falhou com o JSON guardado: pode ser so o endereco que venceu antes da
  // hora. Uma segunda chance, extraindo de novo, antes de desistir.
  let refazer = false;
  if (falhou && velho.usouInfo && !acabou.retentou) {
    acabou.retentou = true;
    esquecerInfo(acabou);
    fila.faixas.unshift(acabou);
    falhou = false;
    refazer = true;
  }

  if (falhou) {
    console.error(t('Não consegui tocar "{0}".', acabou.titulo));
    avisoTemporario(fila.canalTexto, t('Não consegui tocar **{0}**. Pulando.', acabou.titulo));
  }

  // Pular e pular, mesmo com "repetir esta" ligado: senao o botao de
  // proxima so recomecaria a mesma musica.
  const pulou = fila.pularRepeticao;
  fila.pularRepeticao = false;

  // A que acabou vai para o historico, para o botao de voltar ter o que pegar.
  if (acabou && !falhou && !refazer) {
    fila.historico.push(acabou);
    if (fila.historico.length > 50) fila.historico.shift();
  }

  // Repeticao. "esta" devolve a faixa para a frente da fila; "tudo" manda
  // para o fim, para a fila girar sem se esvaziar. Faixa quebrada nao volta:
  // repetiria a falha para sempre.
  if (acabou && !falhou && !refazer && fila.repetir === 'uma' && !pulou) fila.faixas.unshift(acabou);
  else if (acabou && !falhou && !refazer && fila.repetir === 'todas') fila.faixas.push(acabou);

  const faixa = fila.faixas.shift();

  if (!faixa) {
    fila.tocando = false;
    fila.pausado = false;
    fila.atual = null;
    fila.recurso = null;
    await atualizarPainel(fila, fila.canalTexto, false).catch(() => {});

    clearTimeout(fila.timerSaida);

    // Ja fora do canal (um /stop, ou alguem desconectou o bot): nao ha de
    // onde sair, e o "fui embora" de daqui a dois minutos seria mentira.
    if (!conexaoViva(guildId)) {
      await aposentarPainel(fila).catch(() => {});
      return;
    }

    fila.timerSaida = setTimeout(() => {
      if (!pegarFila(guildId).tocando) {
        getVoiceConnection(guildId)?.destroy();
        fila.conexao = null;
        aposentarPainel(fila).catch(() => {});
        // Aviso de saida, nao resposta a ninguem: some sozinho.
        avisoTemporario(fila.canalTexto, fala('saindoOcioso'));
        presenca?.atualizar();
      }
    }, TEMPO_OCIOSO_MS);
    return;
  }

  clearTimeout(fila.timerSaida);
  fila.tocando = true;
  fila.pausado = false;
  fila.atual = faixa;

  // Prepara a faixa: as do Spotify chegam so com o nome, e o link do
  // YouTube e procurado agora; e o JSON da extracao fica guardado. Na
  // maioria das vezes isto ja foi feito enquanto a anterior tocava.
  try {
    await preparar(faixa);
  } catch (e) {
    if (!faixa.url) {
      console.error(t('Pulei "{0}": {1}', faixa.titulo, e.message));
      avisoTemporario(fila.canalTexto, t('Não achei **{0}**. Pulando.', faixa.titulo));
      fila.atual = null; // nao arquiva uma faixa que nunca tocou
      return tocarProxima(guildId, fila.canalTexto);
    }
    // Com link, tenta tocar direto: o cano diz se o video existe mesmo.
  }

  // Enquanto o link era procurado, alguem pode ter mandado parar.
  if (!fila.player || fila.atual !== faixa) return;

  // Agora sim: a faixa tem link e vai tocar. Anotar antes disto encheria o
  // historico de musica que o yt-dlp nao achou.
  historico.anotar(faixa);

  const audio = abrirStream(faixa.url, { volume: fila.volume ?? 100, info: infoFresca(faixa) });
  fila.audio = audio;
  fila.comecouEm = 0;

  const recurso = createAudioResource(audio.saida, { inputType: StreamType.OggOpus });
  fila.recurso = recurso;
  fila.player.play(recurso);

  await atualizarPainel(fila, fila.canalTexto, false).catch(() => {});
  presenca?.atualizar();
  adiantar(fila);
}

/**
 * Prepara a proxima da fila enquanto esta toca: quando a hora chegar, o
 * audio comeca em dois segundos em vez de dez. Chamado sempre que a fila
 * muda; nao repete trabalho ja feito.
 */
function adiantar(fila) {
  const proxima = fila?.faixas[0];
  if (proxima && fila.tocando && !infoFresca(proxima) && !proxima._preparo) {
    preparar(proxima).catch(() => {});
  }
}

/**
 * Refaz o cano de audio da faixa atual, retomando de onde parou.
 *
 * E assim que o volume muda com a musica tocando: o filtro do ffmpeg e
 * decidido quando o processo nasce, entao para mudar e preciso um processo
 * novo. O salto e feito pelo ffmpeg, e o ouvinte perde menos de um segundo.
 */
function refazerStream(fila, alvo = null) {
  if (!fila.atual?.url || !fila.player) return;

  // Sem alvo, refaz de onde esta: e o caso de mudar o volume. Com alvo, e
  // um salto na linha do tempo, pedido pela barra de progresso do painel.
  const posicao =
    alvo === null
      ? (fila.comecouEm ?? 0) + Math.floor((fila.recurso?.playbackDuration ?? 0) / 1000)
      : alvo;

  const velho = fila.audio;

  // O player so vai para Idle quando o cano velho seca. Como vamos matar o
  // velho de proposito, a bandeira evita que isso seja lido como "a musica
  // acabou, passe para a proxima".
  const ficha = (fila.trocandoStream = (fila.trocandoStream || 0) + 1);

  const audio = abrirStream(fila.atual.url, {
    volume: fila.volume ?? 100,
    de: posicao,
    info: infoFresca(fila.atual),
  });
  fila.audio = audio;
  fila.comecouEm = posicao;

  const recurso = createAudioResource(audio.saida, { inputType: StreamType.OggOpus });
  fila.recurso = recurso;
  fila.player.play(recurso);

  if (fila.pausado) fila.player.pause();

  velho?.encerrar();

  // Varios cliques seguidos no volume: so o ultimo baixa a bandeira, e so
  // depois que o cano novo ja comecou a tocar.
  setTimeout(() => {
    if (fila.trocandoStream === ficha) fila.trocandoStream = 0;
  }, 1500).unref?.();
}

/**
 * Embaralha no lugar (Fisher-Yates). Ordenar por Math.random() - 0.5, que e
 * o truque que todo mundo usa, da uma distribuicao torta.
 */
function embaralhar(lista) {
  for (let i = lista.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [lista[i], lista[j]] = [lista[j], lista[i]];
  }
  return lista;
}

/** O bot ainda esta num canal de voz deste servidor? */
function conexaoViva(guildId) {
  const conexao = getVoiceConnection(guildId);
  return Boolean(conexao) && conexao.state.status !== VoiceConnectionStatus.Destroyed;
}

/** Proxima faixa. Com "repetir esta" ligado, pula de verdade. */
function pularFaixa(fila) {
  if (!fila.tocando || !fila.player) return false;
  fila.pularRepeticao = true;
  fila.player.stop(); // dispara o Idle, que chama tocarProxima
  return true;
}

/** Volta para a faixa anterior sem perder a atual. */
function voltarFaixa(fila, guildId) {
  if (!fila.historico.length || !fila.player || !conexaoViva(guildId)) return false;

  const anterior = fila.historico.pop();

  if (fila.atual) fila.faixas.unshift(fila.atual);
  fila.faixas.unshift(anterior);

  // Zera a atual para que tocarProxima nao a arquive de novo no historico.
  fila.atual = null;

  // Tocando, o stop dispara o Idle, que chama tocarProxima. Parado (a fila
  // acabou e o bot ficou de prontidao no canal), nao ha Idle para disparar:
  // chamamos direto.
  if (fila.tocando) fila.player.stop();
  else tocarProxima(guildId, fila.canalTexto).catch(() => {});
  return true;
}

function pararTudo(fila, guildId) {
  fila.faixas = [];
  fila.historico = [];
  fila.tocando = false;
  fila.pausado = false;
  fila.atual = null;
  fila.recurso = null;
  clearTimeout(fila.timerSaida);

  // O player velho sai de cena surdo: o Idle dele chega um instante depois
  // do stop, e sem isto ele passaria para a "proxima" — que, num /stop
  // seguido de /play rapido, seria a musica que acabou de ser pedida.
  if (fila.player) {
    fila.player.removeAllListeners();
    fila.player.on('error', () => {});
    fila.player.stop(true);
    fila.player = null;
  }

  fila.audio?.encerrar();
  fila.audio = null;
  getVoiceConnection(guildId)?.destroy();
  fila.conexao = null;
  fila.canalVoz = null;
}

function garantirConexao(interaction, fila) {
  conectarEm({
    guild: interaction.guild,
    canalVoz: interaction.member.voice?.channel,
    canalTexto: interaction.channel,
    fila,
  });
}

/**
 * Entra no canal de voz e prepara o player. Separado de garantirConexao
 * porque o painel em C# tambem pede musica, e la nao existe interaction:
 * so o servidor, o canal onde o dono esta, e a fila.
 */
function conectarEm({ guild, canalVoz, canalTexto, fila }) {
  fila.canalVoz = canalVoz?.name ?? null;
  if (canalTexto) fila.canalTexto = canalTexto;

  if (!fila.conexao || fila.conexao.state.status === 'destroyed') {
    fila.conexao = joinVoiceChannel({
      channelId: canalVoz.id,
      guildId: guild.id,
      adapterCreator: guild.voiceAdapterCreator,
      selfDeaf: true,
    });

    const conexao = fila.conexao;

    // Desconectado por alguem (botao "desconectar" do Discord, canal
    // apagado, queda de rede). Movido de canal tambem passa por aqui, mas
    // volta a conectar sozinho em instantes; so desistimos se nao voltar.
    conexao.on(VoiceConnectionStatus.Disconnected, async () => {
      try {
        await Promise.race([
          entersState(conexao, VoiceConnectionStatus.Signalling, 5_000),
          entersState(conexao, VoiceConnectionStatus.Connecting, 5_000),
        ]);
      } catch {
        if (fila.conexao !== conexao) return;
        console.log(t('Fui desconectado do canal de voz.'));
        pararTudo(fila, guild.id);
        await aposentarPainel(fila).catch(() => {});
        presenca?.atualizar();
      }
    });

    const player = createAudioPlayer({
      behaviors: { noSubscriber: NoSubscriberBehavior.Pause },
    });
    fila.player = player;

    conexao.subscribe(player);

    player.on(AudioPlayerStatus.Idle, () => {
      if (fila.player !== player) return; // player aposentado
      if (fila.trocandoStream) return; // troca de volume, nao fim de musica
      tocarProxima(guild.id, fila.canalTexto).catch((e) =>
        console.error(t('Erro ao passar para a próxima:'), e.message),
      );
    });

    // So anota: depois de um erro o player vai sozinho para Idle, e e o
    // Idle que passa para a proxima. Chamar tocarProxima aqui tambem pulava
    // duas musicas de uma vez.
    player.on('error', (e) => {
      console.error(t('Erro no player:'), e.message);
    });
  }
}

// ============================================================ comandos

// Quem usa o Discord em ingles ve /back, /queue e /now no lugar dos nomes em
// portugues. O nome de verdade continua o mesmo: e ele que chega no codigo.
const emIngles = (nome) => ({ 'en-US': nome, 'en-GB': nome });

const comandos = [
  new SlashCommandBuilder()
    .setName('play')
    .setDescription(t('Pede uma música ao Alfredo'))
    .addStringOption((o) =>
      o
        .setName('busca')
        .setNameLocalizations(emIngles('query'))
        .setDescription(t('Nome, ou link do YouTube, Spotify, SoundCloud...'))
        .setRequired(true),
    ),
  new SlashCommandBuilder().setName('skip').setDescription(t('Pula a música atual')),
  new SlashCommandBuilder().setName('voltar').setNameLocalizations(emIngles('back')).setDescription(t('Volta para a música anterior')),
  new SlashCommandBuilder().setName('pause').setDescription(t('Pausa a música')),
  new SlashCommandBuilder().setName('resume').setDescription(t('Retoma a música')),
  new SlashCommandBuilder().setName('fila').setNameLocalizations(emIngles('queue')).setDescription(t('Mostra a fila')),
  new SlashCommandBuilder().setName('agora').setNameLocalizations(emIngles('now')).setDescription(t('Mostra o painel do que está tocando')),
  new SlashCommandBuilder().setName('stop').setDescription(t('Limpa a fila e dispensa o Alfredo')),
  new SlashCommandBuilder().setName('alfredo').setDescription(t('Puxa conversa com o mordomo')),
].map((c) => c.toJSON());

async function limparComandosGlobais() {
  const rest = new REST().setToken(TOKEN);
  const globais = await rest.get(Routes.applicationCommands(CLIENT_ID));
  if (!globais.length) return;
  await rest.put(Routes.applicationCommands(CLIENT_ID), { body: [] });
  console.log(t('Removi {0} comandos globais duplicados.', globais.length));
}

async function registrarComandos() {
  const rest = new REST().setToken(TOKEN);
  const rota = GUILD_ID
    ? Routes.applicationGuildCommands(CLIENT_ID, GUILD_ID)
    : Routes.applicationCommands(CLIENT_ID);

  await rest.put(rota, { body: comandos });
  console.log(
    GUILD_ID
      ? t('Comandos registrados no servidor {0}.', GUILD_ID)
      : t('Comandos registrados globalmente (pode levar até 1h para aparecer).'),
  );
}

// ============================================================== cliente

/**
 * Ler o texto das mensagens e um "privileged intent": so funciona se voce
 * ligar em Developer Portal -> Bot -> Message Content Intent. Pedir sem ter
 * ligado nao da um aviso: o Discord recusa a conexao inteira.
 *
 * Por isso perguntamos antes. O app diz nas suas flags se o intent esta
 * liberado, e so entao pedimos.
 */
async function podeLerMensagens() {
  try {
    const rest = new REST({ version: '10' }).setToken(TOKEN);
    const app = await rest.get(Routes.currentApplication());

    const MENSAGEM = 1 << 18; // GATEWAY_MESSAGE_CONTENT
    const MENSAGEM_LIMITADA = 1 << 19; // GATEWAY_MESSAGE_CONTENT_LIMITED

    return (Number(app.flags || 0) & (MENSAGEM | MENSAGEM_LIMITADA)) !== 0;
  } catch {
    return false;
  }
}

// Sem comando de texto nao ha o que ler: nem pedimos o intent. Um bot que
// recebe o conteudo de toda mensagem para ignorar tudo e um bot que coleta
// a toa.
const LE_MENSAGENS = prefixoLigado ? await podeLerMensagens() : false;

const client = new Client({
  intents: [
    GatewayIntentBits.Guilds,
    GatewayIntentBits.GuildVoiceStates,
    ...(LE_MENSAGENS
      ? [GatewayIntentBits.GuildMessages, GatewayIntentBits.MessageContent]
      : []),
  ],
});

let presenca = null;
let jaIniciou = false;

async function aoFicarPronto() {
  if (jaIniciou) return;
  jaIniciou = true;

  // Os icones do player sobem uma vez so; depois disso a chamada so confere.
  await garantirEmojis(client);

  // Players que sobraram de sessoes anteriores saem do chat. Em segundo
  // plano: varrer canais nao pode atrasar o bot de entrar em servico.
  limparPlayersAntigos(client).catch((e) =>
    console.log(t('Não consegui limpar players antigos ({0}).', e.message)),
  );

  if (!precisaAdotar()) {
    try {
      await registrarComandos();
      if (GUILD_ID) await limparComandosGlobais();
    } catch (e) {
      console.error(t('Falhei ao registrar os comandos:'), e.message);
    }
  }

  console.log(t('{0} v{1} online como {2}', NOME, VERSAO, client.user.tag));

  presenca = manterPresenca(client, () => {
    const fila = filaPrincipal();
    return fila?.atual && !fila.pausado ? fila.atual.titulo : null;
  });

  if (precisaAdotar()) {
    const servidores = [...client.guilds.cache.values()];
    if (servidores.length === 1) {
      await adotar(servidores[0]);
    } else if (servidores.length === 0) {
      console.log('');
      console.log(t('Ainda não estou em nenhum servidor. Abra este link e me convide:'));
      console.log('');
      console.log(`  ${linkDeConvite(CLIENT_ID)}`);
      console.log('');
    } else {
      console.log('');
      console.log(t('Estou em mais de um servidor e não sei qual é o seu.'));
      for (const g of servidores) console.log(`  ${g.name}  ->  ${g.id}`);
      console.log('');
    }
  } else {
    console.log(`Patrao: ${ownerId}`);
    console.log(`Acesso: ${acesso}`);
    console.log(
      LE_MENSAGENS
        ? t('Prefixo no chat: {0}  (ex.: {1}play 50 cent)', prefixo, prefixo)
        : prefixoLigado
          ? t('Comandos de texto pedidos, mas o Message Content Intent está desligado em Developer Portal -> Bot -> Privileged Gateway Intents. Só comandos de barra.')
          : t('Comandos de texto desligados por opção. Só comandos de barra.'),
    );
    console.log(t('Servidores autorizados: {0}', [...SERVIDORES_PERMITIDOS].join(', ')));
  }

  for (const guild of client.guilds.cache.values()) {
    if (!servidorPermitido(guild.id)) {
      console.log(t('Saindo de {0} ({1}): não autorizado.', guild.name, guild.id));
      await guild.leave().catch(() => {});
    }
  }
}

function precisaAdotar() {
  return !ownerId || SERVIDORES_PERMITIDOS.size === 0;
}

async function adotar(guild) {
  const dono = await guild.fetchOwner().catch(() => null);
  if (!dono) {
    console.log(t('Não consegui descobrir o dono de {0}. Preencha OWNER_ID no .env.', guild.name));
    return;
  }

  ownerId = dono.id;
  GUILD_ID = guild.id;
  USUARIOS_PERMITIDOS.add(dono.id);
  SERVIDORES_PERMITIDOS.add(guild.id);

  await salvarNoEnv({ GUILD_ID: guild.id, OWNER_ID: dono.id, CLIENT_ID });

  try {
    await registrarComandos();
    await limparComandosGlobais();
  } catch (e) {
    console.error(t('Não consegui registrar os comandos no servidor:'), e.message);
  }

  console.log('');
  console.log(t('Casa adotada: {0} ({1})', guild.name, guild.id));
  console.log(t('Patrão: {0} ({1})', dono.user.tag, dono.id));
  console.log('');
}

client.on('guildCreate', async (guild) => {
  if (precisaAdotar()) return adotar(guild);
  if (!servidorPermitido(guild.id)) {
    console.log(t('Convite recusado: {0} ({1}).', guild.name, guild.id));
    await guild.leave().catch(() => {});
  }
});

client.once('clientReady', aoFicarPronto);

// ====================================================== comandos de barra

client.on('interactionCreate', async (interaction) => {
  if (!interaction.inGuild()) return;
  if (
    !interaction.isChatInputCommand() &&
    !interaction.isButton() &&
    !interaction.isStringSelectMenu()
  ) {
    return;
  }

  const privado = { flags: MessageFlags.Ephemeral };

  if (!servidorPermitido(interaction.guildId)) {
    return interaction
      .reply({ embeds: [aviso(t('Não estou a serviço desta casa.'))], ...privado })
      .catch(() => {});
  }

  if (!podeMandar(interaction)) {
    console.log(t('Recusado: {0} ({1})', interaction.user.tag, interaction.user.id));
    return interaction
      .reply({ embeds: [aviso(fala('recusado'))], ...privado })
      .catch(() => {});
  }

  const fila = pegarFila(interaction.guildId);

  try {
    if (interaction.isStringSelectMenu()) {
      if (interaction.customId === MENU_ESCOLHA) {
        return await aceitarEscolha(interaction, fila);
      }
      if (interaction.customId === MENU_IR) {
        return await pularPara(interaction, fila);
      }
      return;
    }

    if (interaction.isButton()) return await tratarBotao(interaction, fila);
    await tratarComando(interaction, fila, privado);
  } catch (e) {
    console.error(t('Erro em'), interaction.customId || interaction.commandName, e);
    const corpo = { embeds: [aviso(t('Algo deu errado. O console tem os detalhes.'))], ...privado };
    if (interaction.deferred || interaction.replied) {
      interaction.editReply(corpo).catch(() => {});
    } else {
      interaction.reply(corpo).catch(() => {});
    }
  }
});

async function tratarComando(interaction, fila, privado) {
  switch (interaction.commandName) {
    case 'play': {
      if (!interaction.member.voice?.channel) {
        return interaction.reply({ embeds: [aviso(fala('entreNoCanal'))], ...privado });
      }

      const permissoes = interaction.member.voice.channel.permissionsFor(
        interaction.guild.members.me,
      );
      if (!permissoes?.has(['Connect', 'Speak'])) {
        return interaction.reply({ embeds: [aviso(fala('semPermissaoCanal'))], ...privado });
      }

      await interaction.deferReply();

      const pedido = interaction.options.getString('busca').trim();

      // Busca por texto nao toca a primeira que aparecer: mostra as oito
      // primeiras e deixa escolher. Link continua direto, que ja e explicito.
      if (!ehLink(pedido)) {
        return await oferecerEscolha(interaction, fila, pedido);
      }

      let resultado;
      try {
        resultado = await resolverPedido(pedido, LIMITE_PADRAO);
      } catch (e) {
        return interaction.editReply({
          embeds: [aviso(`${fala('naoAchei')} (${e.message.slice(0, 280)})`)],
        });
      }

      const { faixas, nomeColecao, cortada } = resultado;
      const estavaTocando = fila.tocando;

      for (const faixa of faixas) {
        faixa.pedidoPor = interaction.member.displayName;
        fila.faixas.push(faixa);
      }

      garantirConexao(interaction, fila);

      if (faixas.length === 1) {
        const [faixa] = faixas;
        await interaction.editReply({
          embeds: [
            aviso(
              estavaTocando
                ? fala('enfileirada', { titulo: faixa.titulo, posicao: fila.faixas.length })
                : fala('preparando', { titulo: faixa.titulo }),
            ),
          ],
        });
      } else {
        const amostra = faixas.slice(0, 5).map((f, i) => `${i + 1}. ${f.titulo}`).join('\n');
        const resto = faixas.length > 5 ? t('\n...e mais {0}.', faixas.length - 5) : '';
        const nome = nomeColecao ? `${nomeColecao} — ` : '';
        const corte = cortada
          ? t('\n\nPeguei as primeiras {0}; o resto ficou de fora.', LIMITE_PADRAO)
          : '';
        const spotify =
          faixas[0].fonte === 'spotify'
            ? t('\n\nVindas do Spotify: procuro cada uma no YouTube na hora de tocar.')
            : '';

        await interaction.editReply({
          embeds: [
            new EmbedBuilder()
              .setColor(COR)
              .setTitle(t('{0}{1} músicas na fila', nome, faixas.length))
              .setDescription(amostra + resto + corte + spotify),
          ],
        });
      }

      if (!estavaTocando) {
        tocarProxima(interaction.guildId, interaction.channel).catch((e) =>
          console.error(t('Erro ao começar:'), e.message),
        );
      } else {
        // O player mostra o "a seguir": tem de saber da faixa nova.
        await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});
        adiantar(fila);
      }
      return;
    }

    case 'skip': {
      if (!fila.tocando) {
        return interaction.reply({ embeds: [aviso(fala('nadaTocando'))], ...privado });
      }
      await interaction.reply({ embeds: [aviso(fala('pulando'))] });
      pularFaixa(fila);
      return;
    }

    case 'voltar': {
      if (!voltarFaixa(fila, interaction.guildId)) {
        return interaction.reply({
          embeds: [aviso(t('Não há nada antes desta.'))],
          ...privado,
        });
      }
      return interaction.reply({ embeds: [aviso(fala('voltando'))] });
    }

    case 'pause': {
      if (!fila.tocando) {
        return interaction.reply({ embeds: [aviso(fala('nadaTocando'))], ...privado });
      }
      fila.player.pause();
      fila.pausado = true;
      await atualizarPainel(fila, fila.canalTexto, true);
      presenca?.atualizar();
      return interaction.reply({ embeds: [aviso(fala('pausado'))] });
    }

    case 'resume': {
      if (!fila.tocando) {
        return interaction.reply({ embeds: [aviso(fala('nadaTocando'))], ...privado });
      }
      fila.player?.unpause();
      fila.pausado = false;
      await atualizarPainel(fila, fila.canalTexto, false);
      presenca?.atualizar();
      return interaction.reply({ embeds: [aviso(fala('retomando'))] });
    }

    case 'agora': {
      if (!fila.atual) {
        return interaction.reply({ embeds: [aviso(fala('nadaTocando'))], ...privado });
      }
      // Um painel novo substitui o antigo, para os botoes ficarem a mao.
      await aposentarPainel(fila);
      fila.canalTexto = interaction.channel;
      await interaction.reply(corpoDoPainel(fila, fila.pausado));
      adotarPainel(fila, await interaction.fetchReply());
      return;
    }

    case 'fila': {
      if (!fila.faixas.length) {
        return interaction.reply({
          embeds: [
            aviso(fila.atual ? t('Tocando **{0}**. Nada mais na fila.', fila.atual.titulo) : fala('filaVazia')),
          ],
        });
      }

      const linhas = fila.faixas
        .slice(0, 20)
        .map((f, i) => `**${i + 1}.** ${f.titulo} — ${formatarDuracao(f.duracao)} *(${f.pedidoPor})*`)
        .join('\n');
      const extra = fila.faixas.length > 20 ? t('\n\n...e mais {0}.', fila.faixas.length - 20) : '';

      return interaction.reply({
        embeds: [
          new EmbedBuilder()
            .setColor(COR)
            .setTitle(t('Fila — {0} na espera', fila.faixas.length))
            .setDescription((fila.atual ? t('Agora: **{0}**\n\n', fila.atual.titulo) : '') + linhas + extra),
        ],
      });
    }

    case 'stop': {
      pararTudo(fila, interaction.guildId);
      await aposentarPainel(fila);
      presenca?.atualizar();
      return interaction.reply({ embeds: [aviso(fala('encerrando'))] });
    }

    case 'alfredo': {
      return interaction.reply({
        embeds: [
          new EmbedBuilder()
            .setColor(COR)
            .setAuthor({ name: t('{0}, da casa desde {1}', NOME, ANO) })
            .setDescription(fala('conversa', { ano: ANO })),
        ],
      });
    }
  }
}

// ============================================================== botoes

// ================================================= comandos de texto

/**
 * Faz uma mensagem comum se passar por uma interaction, para os mesmos
 * handlers servirem os dois caminhos.
 *
 * Duas diferencas que importam: nao existe resposta efemera num canal de
 * texto (as flags caem fora), e a primeira resposta vira uma mensagem que
 * as seguintes editam, imitando o deferReply/editReply.
 */
function comoInteracao(mensagem, comando, argumento) {
  let resposta = null;

  // Num canal de texto nao existe resposta efemera: so essa bandeira cai.
  // As outras ficam — o player e Components V2, e sem a bandeira dele o
  // Discord recusa a mensagem (era o que quebrava o !agora).
  const semFlags = (corpo) => {
    const limpo = { ...corpo };
    if (typeof limpo.flags === 'number') {
      limpo.flags &= ~MessageFlags.Ephemeral;
      if (!limpo.flags) delete limpo.flags;
    } else {
      delete limpo.flags;
    }
    return limpo;
  };

  const responder = async (corpo) => {
    if (resposta) return resposta.edit(semFlags(corpo));
    resposta = await mensagem.reply({ ...semFlags(corpo), allowedMentions: { repliedUser: false } });
    return resposta;
  };

  return {
    commandName: comando,
    customId: null,
    user: mensagem.author,
    member: mensagem.member,
    guild: mensagem.guild,
    guildId: mensagem.guildId,
    channel: mensagem.channel,
    deferred: false,
    replied: false,
    options: { getString: () => argumento },
    deferReply: async () => {
      await mensagem.channel.sendTyping().catch(() => {});
    },
    reply: responder,
    editReply: responder,
    fetchReply: async () => resposta,
    followUp: (corpo) => mensagem.channel.send(semFlags(corpo)),
  };
}

const COMANDOS_DE_TEXTO = new Set([
  'play', 'tocar', 'p',
  'skip', 'pular', 's',
  'voltar',
  'pause', 'pausar',
  'resume', 'retomar',
  'fila', 'queue', 'q',
  'agora',
  'stop', 'parar',
  'alfredo',
]);

// Apelidos: o nome que a pessoa escreve e o comando que existe de verdade.
const APELIDOS = {
  tocar: 'play', p: 'play',
  pular: 'skip', s: 'skip',
  pausar: 'pause',
  retomar: 'resume',
  queue: 'fila', q: 'fila',
  parar: 'stop',
};

client.on('messageCreate', async (mensagem) => {
  if (!prefixoLigado) return;
  if (mensagem.author.bot || !mensagem.inGuild()) return;
  if (!mensagem.content.startsWith(prefixo)) return;

  const corpo = mensagem.content.slice(prefixo.length).trim();
  if (!corpo) return;

  const [cru, ...resto] = corpo.split(/\s+/);
  const nome = cru.toLowerCase();
  const argumento = resto.join(' ');

  // Trocar o prefixo e do dono: senao qualquer um muda e ninguem acha mais.
  if (nome === 'prefixo') {
    if (mensagem.author.id !== ownerId) {
      return mensagem.reply({ embeds: [aviso(fala('recusado'))] }).catch(() => {});
    }

    const r = await executarAcao('prefixo', argumento);
    return mensagem
      .reply({
        embeds: [
          aviso(
            r.ok
              ? t('Pois não. Agora é `{0}play`.', prefixo)
              : t('Um prefixo tem de 1 a 5 caracteres, sem espaços.'),
          ),
        ],
      })
      .catch(() => {});
  }

  if (!COMANDOS_DE_TEXTO.has(nome)) return;

  if (!servidorPermitido(mensagem.guildId)) return;

  const falso = comoInteracao(mensagem, APELIDOS[nome] ?? nome, argumento);

  if (!podeMandar(falso)) {
    console.log(t('Recusado: {0} ({1})', mensagem.author.tag, mensagem.author.id));
    return mensagem.reply({ embeds: [aviso(fala('recusado'))] }).catch(() => {});
  }

  if (falso.commandName === 'play' && !argumento) {
    return mensagem
      .reply({ embeds: [aviso(t('Peça assim: `{0}play nome da música`', prefixo))] })
      .catch(() => {});
  }

  try {
    await tratarComando(falso, pegarFila(mensagem.guildId), {});
  } catch (e) {
    console.error(t('Erro em'), nome, e);
    mensagem.reply({ embeds: [aviso(t('Algo deu errado. O console tem os detalhes.'))] }).catch(() => {});
  }
});

// =========================================================== escolher

function ehLink(texto) {
  return /^https?:\/\//i.test(texto);
}

/**
 * Buscas em aberto, por mensagem. Guardamos quem pediu para ninguem
 * sequestrar a escolha alheia, e a hora para expirar sem vazar memoria.
 * @type {Map<string, {faixas: object[], dono: string, em: number}>}
 */
const escolhasPendentes = new Map();

function limparEscolhasVelhas() {
  const limite = Date.now() - ESCOLHA_EXPIRA_MS;
  for (const [id, e] of escolhasPendentes) {
    if (e.em < limite) escolhasPendentes.delete(id);
  }
}

async function oferecerEscolha(interaction, fila, termo) {
  let faixas;
  try {
    faixas = await buscarVarias(termo, RESULTADOS_DA_BUSCA);
  } catch (e) {
    return interaction.editReply({
      embeds: [aviso(`${fala('naoAchei')} (${e.message.slice(0, 280)})`)],
    });
  }

  if (!faixas.length) {
    return interaction.editReply({ embeds: [aviso(fala('naoAchei'))] });
  }

  // Resultado unico nao merece pergunta.
  if (faixas.length === 1) {
    return await enfileirarUma(interaction, fila, faixas[0]);
  }

  const mensagem = await interaction.editReply(montarEscolha(termo, faixas));

  limparEscolhasVelhas();
  escolhasPendentes.set(mensagem.id, {
    faixas,
    dono: interaction.user.id,
    em: Date.now(),
  });

  // Lista que ninguem escolheu sai do chat quando expira, em vez de ficar
  // la com um menu que so responde "expirou".
  setTimeout(() => {
    if (!escolhasPendentes.delete(mensagem.id)) return;
    mensagem.delete().catch(() => {});
  }, ESCOLHA_EXPIRA_MS).unref?.();
}

async function aceitarEscolha(interaction, fila) {
  const pendente = escolhasPendentes.get(interaction.message.id);

  if (!pendente) {
    return interaction.update({
      embeds: [aviso(t('Essa lista expirou. Peça de novo, por favor.'))],
      components: [],
    });
  }

  if (interaction.user.id !== pendente.dono) {
    return interaction.reply({
      embeds: [aviso(t('Essa lista é de outra pessoa. Peça a sua com /play.'))],
      flags: MessageFlags.Ephemeral,
    });
  }

  const faixa = pendente.faixas[Number(interaction.values[0])];
  if (!faixa) return;

  escolhasPendentes.delete(interaction.message.id);

  await interaction.update({
    embeds: [aviso(t('Escolhida: **{0}**', faixa.titulo))],
    components: [],
  });

  await enfileirarUma(interaction, fila, faixa, { jaRespondeu: true });
}

/** Poe uma faixa na fila e comeca a tocar, se ainda nao estiver tocando. */
async function enfileirarUma(interaction, fila, faixa, { jaRespondeu = false } = {}) {
  const canalVoz = interaction.member.voice?.channel;

  if (!canalVoz) {
    const corpo = { embeds: [aviso(fala('entreNoCanal'))] };
    return jaRespondeu ? interaction.followUp(corpo) : interaction.editReply(corpo);
  }

  const estavaTocando = fila.tocando;

  faixa.pedidoPor = interaction.member.displayName;
  fila.faixas.push(faixa);

  garantirConexao(interaction, fila);

  if (!jaRespondeu) {
    await interaction.editReply({
      embeds: [
        aviso(
          estavaTocando
            ? fala('enfileirada', { titulo: faixa.titulo, posicao: fila.faixas.length })
            : fala('preparando', { titulo: faixa.titulo }),
        ),
      ],
    });
  }

  if (!estavaTocando) {
    tocarProxima(interaction.guildId, interaction.channel).catch((e) =>
      console.error(t('Erro ao começar:'), e.message),
    );
  } else {
    await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});
    adiantar(fila);
  }
}

/**
 * Pula direto para uma faixa da espera. As que ficaram para tras nao somem:
 * vao para o historico, entao o botao de voltar desfaz o salto.
 */
async function pularPara(interaction, fila) {
  const destino = Number(interaction.values[0]);

  if (!Number.isInteger(destino) || destino < 0 || destino >= fila.faixas.length) {
    return interaction.reply({
      embeds: [aviso(t('A fila mudou. Abra o painel de novo.'))],
      flags: MessageFlags.Ephemeral,
    });
  }

  await interaction.deferUpdate();

  const puladas = fila.faixas.splice(0, destino);
  fila.historico.push(...puladas);
  while (fila.historico.length > 50) fila.historico.shift();

  // Idle -> tocarProxima pega a nova primeira. Sem repetir a atual, mesmo
  // com "repetir esta" ligado: a pessoa escolheu outra.
  if (!pularFaixa(fila)) await tocarProxima(interaction.guildId, fila.canalTexto);
}

async function tratarBotao(interaction, fila) {
  const id = interaction.customId;

  if (id === BOTAO_CANCELAR_ESCOLHA) {
    const pendente = escolhasPendentes.get(interaction.message.id);
    if (pendente && pendente.dono !== interaction.user.id) {
      return interaction.reply({
        embeds: [aviso(t('Essa lista é de outra pessoa. Peça a sua com /play.'))],
        flags: MessageFlags.Ephemeral,
      });
    }

    // Desistiu: a lista some do chat. Nao ha o que guardar dela.
    escolhasPendentes.delete(interaction.message.id);
    await interaction.deferUpdate();
    return interaction.message.delete().catch(() =>
      interaction
        .editReply({ embeds: [aviso(t('Como quiser. Fico de prontidão.'))], components: [] })
        .catch(() => {}),
    );
  }

  if (id === BOTOES.FILA) {
    const linhas = fila.faixas
      .slice(0, 15)
      .map((f, i) => `**${i + 1}.** ${f.titulo}`)
      .join('\n');

    return interaction.reply({
      embeds: [
        aviso(
          fila.faixas.length
            ? t('**Na espera ({0}):**\n{1}', fila.faixas.length, linhas) +
              (fila.faixas.length > 15 ? t('\n...e mais {0}.', fila.faixas.length - 15) : '')
            : fala('filaVazia'),
        ),
      ],
      flags: MessageFlags.Ephemeral,
    });
  }

  // Os demais mexem na reproducao: respondem editando o proprio painel.
  await interaction.deferUpdate();

  switch (id) {
    case BOTOES.PAUSAR: {
      if (fila.pausado) {
        fila.player?.unpause();
        fila.pausado = false;
      } else {
        fila.player?.pause();
        fila.pausado = true;
      }
      presenca?.atualizar();
      break;
    }

    case BOTOES.PULAR: {
      pularFaixa(fila);
      return; // tocarProxima ja redesenha o painel
    }

    case BOTOES.VOLTAR: {
      voltarFaixa(fila, interaction.guildId);
      return; // idem
    }

    case BOTOES.PARAR: {
      pararTudo(fila, interaction.guildId);
      presenca?.atualizar();
      // Parou pelo botao: o player sai do chat, como em qualquer outro fim.
      fila.painel = null;
      await apagarOuDespedir(interaction.message, fala('encerrando'));
      return;
    }

    case BOTOES.EMBARALHAR: {
      embaralhar(fila.faixas);
      break;
    }

    case BOTOES.REPETIR: {
      const atual = REPETICAO.indexOf(fila.repetir ?? 'nao');
      fila.repetir = REPETICAO[(atual + 1) % REPETICAO.length];
      break;
    }

    case BOTOES.VOLUME_MAIS:
    case BOTOES.VOLUME_MENOS: {
      const passo = id === BOTOES.VOLUME_MAIS ? VOLUME_PASSO : -VOLUME_PASSO;

      fila.volume = Math.min(VOLUME_MAX, Math.max(VOLUME_MIN, (fila.volume ?? 100) + passo));
      if (fila.tocando) refazerStream(fila);
      break;
    }
  }

  await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});

  adiantar(fila);
}

// ======================================================== vida na casa

const podeCumprimentar = criarLimitador(2 * 60 * 60 * 1000); // 2h por pessoa

client.on('voiceStateUpdate', async (antes, depois) => {
  // --- alguem chegou: o mordomo recebe ------------------------------------
  const entrou = !antes.channelId && depois.channelId;
  const membro = depois.member;

  if (entrou && membro && !membro.user.bot && servidorPermitido(depois.guild.id)) {
    const fila = pegarFila(depois.guild.id);
    const canal = fila.canalTexto ?? depois.guild.systemChannel;

    // Nem toda chegada merece comentario: senao cansa.
    if (canal && Math.random() < 0.35 && podeCumprimentar(membro.id)) {
      avisoTemporario(canal, fala('chegouNaVoz', { nome: membro.displayName }), 5 * 60_000);
    }
  }

  // --- o proprio bot foi arrastado para outro canal -----------------------
  if (depois.id === client.user?.id && depois.channel && antes.channelId !== depois.channelId) {
    pegarFila(depois.guild.id).canalVoz = depois.channel.name;
  }

  // --- ficou sozinho: o mordomo se retira ---------------------------------
  const canalAntigo = antes.channel;
  if (!canalAntigo) return;

  const conexao = getVoiceConnection(canalAntigo.guild.id);
  if (!conexao) return;
  if (canalAntigo.id !== conexao.joinConfig.channelId) return;
  if (canalAntigo.members.filter((m) => !m.user.bot).size > 0) return;

  const fila = pegarFila(canalAntigo.guild.id);
  pararTudo(fila, canalAntigo.guild.id);
  await aposentarPainel(fila);
  presenca?.atualizar();
});

// ================================================ painel em C# (local)

function lerStatus() {
  const fila = filaPrincipal();
  const guild = GUILD_ID ? client.guilds.cache.get(GUILD_ID) : null;

  return {
    versao: VERSAO,
    online: client.isReady(),
    bot: client.user
      ? {
          tag: client.user.tag,
          nome: client.user.username,
          id: client.user.id,
          avatar: client.user.displayAvatarURL({ size: 256, extension: 'png' }),
        }
      : null,
    servidor: guild
      ? { nome: guild.name, id: guild.id, membros: guild.memberCount }
      : null,
    acesso,
    acessos: ACESSOS,
    prefixo,
    prefixoLigado,

    // O painel precisa distinguir "desligado por opcao" de "ligado, mas o
    // Discord nao deixa ler mensagem": o segundo caso tem conserto no
    // Portal, o primeiro e so um interruptor.
    leMensagens: LE_MENSAGENS,
    ping: Math.max(0, Math.round(client.ws.ping)),
    uptimeMs: Date.now() - INICIADO_EM,
    canalVoz: fila?.canalVoz ?? null,
    tocando: Boolean(fila?.atual),
    pausado: Boolean(fila?.pausado),
    atual: fila?.atual
      ? {
          titulo: fila.atual.titulo,
          url: fila.atual.url,
          duracao: fila.atual.duracao,
          decorrido:
            (fila.comecouEm ?? 0) +
            Math.floor((fila.recurso?.playbackDuration ?? 0) / 1000),
          pedidoPor: fila.atual.pedidoPor ?? null,
          fonte: fila.atual.fonte ?? null,
        }
      : null,
    fila:
      fila?.faixas.slice(0, 25).map((f) => ({
        titulo: f.titulo,
        duracao: f.duracao,
        pedidoPor: f.pedidoPor ?? null,
        fonte: f.fonte ?? null,
      })) ?? [],
    totalNaFila: fila?.faixas.length ?? 0,
    historico: fila?.historico.length ?? 0,
  };
}

async function executarAcao(acao, valor) {
  const fila = filaPrincipal();
  if (!fila) return { ok: false, mensagem: t('sem servidor') };

  switch (acao) {
    case 'prefixo': {
      const novo = String(valor || '').trim();
      if (!novo || novo.length > 5 || /\s/.test(novo)) {
        return { ok: false, mensagem: t('prefixo inválido') };
      }
      prefixo = novo;
      await salvarNoEnv({ PREFIXO: novo });
      console.log(t('Prefixo do chat agora é "{0}".', novo));
      return { ok: true, mensagem: `prefixo: ${novo}` };
    }

    case 'prefixo_ligado': {
      const ligar = String(valor) === '1' || valor === true;

      prefixoLigado = ligar;
      await salvarNoEnv({ PREFIXO_LIGADO: ligar ? '1' : '0' });

      // Ligar de verdade exige os intents, que so se pedem no login.
      const valeAgora = !ligar || LE_MENSAGENS;

      console.log(
        ligar
          ? valeAgora
            ? t('Comandos de texto ligados. Prefixo "{0}".', prefixo)
            : t('Comandos de texto ligados; valem quando você religar o bot.')
          : t('Comandos de texto desligados.'),
      );

      return {
        ok: true,
        mensagem: valeAgora ? 'pronto' : t('precisa religar o bot'),
        precisaReligar: !valeAgora,
      };
    }

    case 'acesso': {
      const novo = String(valor || '').trim().toLowerCase();

      if (!ACESSOS.includes(novo)) {
        return { ok: false, mensagem: t('acesso inválido') };
      }

      acesso = novo;
      await salvarNoEnv({ ACESSO: novo });
      console.log(t('Acesso agora é "{0}".', novo));

      return { ok: true, mensagem: `acesso: ${novo}` };
    }

    case 'tocar':
      return await pedirDoPainel(fila, String(valor || ''));

    // Saltar na faixa atual. O ffmpeg e quem salta: nasce um cano novo
    // pedindo o audio a partir do segundo escolhido.
    case 'saltar': {
      const segundo = Math.floor(Number(valor));

      if (!Number.isFinite(segundo) || segundo < 0) {
        return { ok: false, mensagem: t('segundo inválido') };
      }
      if (!fila.tocando || !fila.atual) return { ok: false, mensagem: t('nada tocando') };

      // Faixa ao vivo, ou de duracao desconhecida: nao da para saltar com
      // confianca, e o ffmpeg ficaria procurando um ponto que nao existe.
      const total = fila.atual.duracao ?? 0;
      if (total <= 0) return { ok: false, mensagem: t('esta faixa não aceita salto') };

      // Dois segundos antes do fim: saltar para o ultimo instante faria o
      // cano secar na hora e parecer que a musica foi pulada.
      const onde = Math.min(segundo, Math.max(0, total - 2));

      refazerStream(fila, onde);

      return { ok: true, mensagem: t('saltei para {0}s', onde) };
    }

    // O que ja tocou, do disco: sobrevive a reiniciar o bot, ao contrario
    // do historico de memoria que o botao de voltar usa.
    case 'historico':
      return {
        ok: true,
        resultados: historico.listar(50).map((h) => ({
          titulo: h.titulo,
          url: h.url,
          canal: h.pedidoPor,
          duracao: h.duracao,
          quando: h.quando,
        })),
      };

    case 'limpar_historico':
      return historico.limpar()
        ? { ok: true, mensagem: t('histórico limpo') }
        : { ok: false, mensagem: t('não consegui apagar o arquivo') };

    // Busca para o painel: devolve a lista para a pessoa escolher, em vez
    // de tocar o primeiro resultado como faz o 'tocar'. Nada entra na fila
    // aqui; quem escolher manda um 'tocar' com o link.
    case 'buscar': {
      // O painel manda "fonte|texto". Como um titulo pode ter barra, so o
      // primeiro pedaco conta, e so se for uma fonte que existe — senao a
      // linha inteira e o que a pessoa escreveu.
      const bruto = String(valor || '').trim();
      const corte = bruto.indexOf('|');
      const talvez = corte > 0 ? bruto.slice(0, corte) : '';
      const conhecida = talvez === 'music' || talvez === 'youtube';

      const fonte = conhecida ? talvez : 'youtube';
      const texto = (conhecida ? bruto.slice(corte + 1) : bruto).trim();

      if (texto.length < 2) return { ok: false, mensagem: t('escreva o que procurar') };

      try {
        // O painel pede os detalhes do Music depois (acao 'detalhes'): a lista
        // aparece na metade do tempo.
        const faixas = await buscarNaFonte(fonte, texto, 10, false);

        if (!faixas.length) {
          return { ok: false, mensagem: t('não achei nada para "{0}"', texto) };
        }

        return {
          ok: true,
          mensagem: `${faixas.length} achadas`,
          resultados: faixas.map((f) => ({
            titulo: f.titulo,
            url: f.url,
            canal: f.canal,
            duracao: f.duracao,
          })),
        };
      } catch (erro) {
        return { ok: false, mensagem: t('a busca falhou: {0}', erro.message) };
      }
    }

    // Duração e canal do que a busca do Music mostrou sem eles.
    case 'detalhes': {
      const ids = String(valor || '')
        .split(',')
        .map((id) => id.trim())
        .filter(Boolean);
      const mapa = await detalharVideos(ids);

      return {
        ok: true,
        resultados: [...mapa].map(([id, d]) => ({
          url: `https://music.youtube.com/watch?v=${id}`,
          duracao: d.duracao ?? 0,
          canal: d.canal ?? null,
        })),
      };
    }

    // Reordenar e tirar faixas: o painel manda indices da fila de espera,
    // contados do zero. A faixa que esta tocando nao entra na conta.
    case 'mover': {
      const [de, para] = String(valor || '').split(',').map(Number);

      if (!Number.isInteger(de) || !Number.isInteger(para)) {
        return { ok: false, mensagem: t('índices inválidos') };
      }
      if (de < 0 || de >= fila.faixas.length || para < 0 || para >= fila.faixas.length) {
        return { ok: false, mensagem: t('a fila mudou; tente de novo') };
      }
      if (de === para) return { ok: true };

      const [faixa] = fila.faixas.splice(de, 1);
      fila.faixas.splice(para, 0, faixa);

      await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});

      adiantar(fila);
      return { ok: true, mensagem: `movida: ${faixa.titulo}` };
    }

    case 'remover': {
      const indice = Number(valor);

      if (!Number.isInteger(indice) || indice < 0 || indice >= fila.faixas.length) {
        return { ok: false, mensagem: t('a fila mudou; tente de novo') };
      }

      const [faixa] = fila.faixas.splice(indice, 1);

      await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});

      adiantar(fila);
      return { ok: true, mensagem: t('fora da fila: {0}', faixa.titulo) };
    }

    // Esvazia so a espera: a faixa que esta tocando segue ate o fim.
    case 'limpar_fila': {
      const quantas = fila.faixas.length;
      if (!quantas) return { ok: true, mensagem: t('a fila já estava vazia') };

      fila.faixas.length = 0;
      console.log(t('Fila limpa pelo painel ({0} fora).', quantas));

      await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});

      adiantar(fila);
      return { ok: true, mensagem: quantas === 1 ? t('1 música fora da fila') : t('{0} músicas fora da fila', quantas) };
    }

    case 'pausar':
      if (!fila.tocando) return { ok: false, mensagem: t('nada tocando') };
      fila.player?.pause();
      fila.pausado = true;
      break;

    case 'retomar':
      if (!fila.tocando) return { ok: false, mensagem: t('nada tocando') };
      fila.player?.unpause();
      fila.pausado = false;
      break;

    case 'pular':
      if (!pularFaixa(fila)) return { ok: false, mensagem: t('nada tocando') };
      return { ok: true };

    case 'voltar':
      if (!voltarFaixa(fila, GUILD_ID || filaId(fila))) return { ok: false, mensagem: t('sem histórico') };
      return { ok: true };

    case 'parar':
      pararTudo(fila, GUILD_ID || filaId(fila));
      await aposentarPainel(fila);
      presenca?.atualizar();
      return { ok: true };

    default:
      return { ok: false, mensagem: t('ação desconhecida: {0}', acao) };
  }

  presenca?.atualizar();
  await atualizarPainel(fila, fila.canalTexto, fila.pausado).catch(() => {});
  adiantar(fila);
  return { ok: true };
}

/**
 * Pedido feito pelo painel do Windows, nao pelo Discord.
 *
 * Sem interaction, o bot precisa decidir sozinho onde tocar: entra no canal
 * de voz onde o dono esta. Se ele nao esta em nenhum, nao ha onde tocar, e
 * a recusa explica isso em vez de so falhar.
 */
async function pedirDoPainel(fila, pedido) {
  pedido = pedido.trim();
  if (!pedido) return { ok: false, mensagem: t('pedido vazio') };

  const guild = client.guilds.cache.get(GUILD_ID || [...client.guilds.cache.keys()][0]);
  if (!guild) return { ok: false, mensagem: t('Não estou em nenhum servidor.') };

  const membro = ownerId ? await guild.members.fetch(ownerId).catch(() => null) : null;
  const canalVoz = membro?.voice?.channel;

  if (!canalVoz) {
    return { ok: false, mensagem: t('Entre num canal de voz da casa antes de pedir.') };
  }

  const permissoes = canalVoz.permissionsFor(guild.members.me);
  if (!permissoes?.has(['Connect', 'Speak'])) {
    return { ok: false, mensagem: t('Não tenho permissão de falar em {0}.', canalVoz.name) };
  }

  let resultado;
  try {
    resultado = await resolverPedido(pedido, LIMITE_PADRAO);
  } catch (e) {
    return { ok: false, mensagem: e.message.slice(0, 280) };
  }

  const { faixas, nomeColecao } = resultado;
  if (!faixas.length) return { ok: false, mensagem: t('Não achei nada com isso.') };

  const estavaTocando = fila.tocando;
  for (const faixa of faixas) {
    faixa.pedidoPor = membro.displayName;
    fila.faixas.push(faixa);
  }

  const canalTexto = fila.canalTexto ?? guild.systemChannel ?? null;
  conectarEm({ guild, canalVoz, canalTexto, fila });

  if (!estavaTocando) {
    tocarProxima(guild.id, canalTexto).catch((e) =>
      console.error(t('Erro ao começar:'), e.message),
    );
  } else {
    await atualizarPainel(fila, canalTexto, fila.pausado).catch(() => {});
    adiantar(fila);
  }

  const mensagem =
    faixas.length === 1
      ? t('Na fila: {0}', faixas[0].titulo)
      : t('{0} músicas na fila{1}', faixas.length, nomeColecao ? ` (${nomeColecao})` : '');

  return { ok: true, mensagem };
}

let desligando = false;

async function desligarComElegancia(codigo = 0) {
  if (desligando) return;
  desligando = true;

  console.log(t('Encerrando. Até logo.'));
  historico.gravarAgora();
  for (const [guildId, fila] of filas) {
    pararTudo(fila, guildId);
    await aposentarPainel(fila).catch(() => {});
  }
  await client.destroy().catch(() => {});
  process.exit(codigo);
}

// ================================================================ subida

try {
  await iniciarServidorStatus({
    lerStatus,
    executar: executarAcao,
    aoDesligar: () => desligarComElegancia(0),
  });
  console.log(t('Painel local escutando em http://127.0.0.1:{0}', PORTA));
} catch (e) {
  if (e.jaRodando) {
    console.error(t('O Alfredo já está rodando nesta máquina. Fechando esta cópia.'));
    process.exit(0);
  }
  console.error(t('Não consegui abrir o servidor de status:'), e.message);
  process.exit(1);
}

client.on('error', (e) => console.error(t('Erro no cliente:'), e.message));
process.on('unhandledRejection', (e) => console.error(t('Promise rejeitada:'), e));
process.on('SIGINT', () => desligarComElegancia(0));
process.on('SIGTERM', () => desligarComElegancia(0));

// Login que falha nao pode virar so uma "Promise rejeitada" no console: o
// painel le a ultima linha para dizer o que houve.
client.login(TOKEN).catch((e) => {
  const codigo = e?.code ?? '';
  if (codigo === 'TokenInvalid' || /invalid token/i.test(e?.message ?? '')) {
    console.error(t('O Discord recusou o token. Gere um novo no Developer Portal (Bot -> Reset Token) e cole no painel.'));
    process.exit(2);
  }
  if (/disallowed intents/i.test(e?.message ?? '')) {
    console.error(t('O Discord recusou as permissões pedidas. Ligue o Message Content Intent no Developer Portal, ou desligue os comandos de texto no painel.'));
    process.exit(3);
  }
  console.error(t('Não consegui entrar no Discord: {0}', e?.message ?? e));
  process.exit(1);
});
