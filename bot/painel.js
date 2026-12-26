// O painel de "tocando agora": capa, barra de progresso e botoes de controle.
//
// Em vez de mandar uma mensagem nova a cada musica, o Alfredo mantem UM painel
// no canal e vai editando. Assim o chat nao vira uma lista de avisos e os
// botoes ficam sempre na ultima mensagem, onde a mao alcanca.

import {
  EmbedBuilder,
  ActionRowBuilder,
  ButtonBuilder,
  ButtonStyle,
  StringSelectMenuBuilder,
  ContainerBuilder,
  SectionBuilder,
  TextDisplayBuilder,
  ThumbnailBuilder,
  SeparatorBuilder,
  MessageFlags,
} from 'discord.js';

import { readFileSync, writeFileSync, rmSync } from 'node:fs';
import { emoji } from './emojis-app.js';
import { arquivoDeDados } from './dados.js';
import { t } from './idioma.js';

// Onde esta o player vivo, para apagar na proxima vez que o bot ligar se ele
// tiver sido derrubado sem tempo de se despedir (luz, Gerenciador de Tarefas).
const REGISTRO = arquivoDeDados('player-no-chat.json');

function anotarPlayer(mensagem) {
  try {
    writeFileSync(REGISTRO, JSON.stringify({ canal: mensagem.channelId, mensagem: mensagem.id }));
  } catch {
    // sem o registro, a limpeza da proxima abertura so varre o canal
  }
}

function esquecerPlayer() {
  try {
    rmSync(REGISTRO, { force: true });
  } catch {
    // idem
  }
}

function lerRegistro() {
  try {
    return JSON.parse(readFileSync(REGISTRO, 'utf8'));
  } catch {
    return null;
  }
}

export const COR = 0x2b6cb0;
export const COR_PAUSADO = 0x6b7280;

export const BOTOES = {
  VOLTAR: 'alfredo:voltar',
  PAUSAR: 'alfredo:pausar',
  PULAR: 'alfredo:pular',
  PARAR: 'alfredo:parar',
  FILA: 'alfredo:fila',
  EMBARALHAR: 'alfredo:embaralhar',
  REPETIR: 'alfredo:repetir',
  VOLUME_MAIS: 'alfredo:volume+',
  VOLUME_MENOS: 'alfredo:volume-',
  VOLUME_MOSTRADOR: 'alfredo:volume',
};

export const MENU_IR = 'alfredo:ir';

/** Os tres estados do botao de repetir, em ordem de clique. */
export const REPETICAO = ['nao', 'todas', 'uma'];

export const VOLUME_MIN = 10;
export const VOLUME_MAX = 150;
export const VOLUME_PASSO = 10;

export function formatarDuracao(segundos) {
  if (!segundos || !Number.isFinite(segundos) || segundos <= 0) return '--:--';

  const total = Math.floor(segundos);
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const s = total % 60;

  const dois = (n) => String(n).padStart(2, '0');
  return h > 0 ? `${h}:${dois(m)}:${dois(s)}` : `${m}:${dois(s)}`;
}

/** Capa do video, quando der para deduzir pelo link. */
function capa(url) {
  if (!url) return null;
  const id = url.match(/(?:v=|youtu\.be\/|shorts\/)([A-Za-z0-9_-]{11})/);
  return id ? `https://img.youtube.com/vi/${id[1]}/mqdefault.jpg` : null;
}

/** Barra de progresso em blocos. */

const NOMES_FONTE = {
  youtube: 'YouTube',
  music: 'YouTube Music',
  spotify: t('Spotify (tocado pelo YouTube)'),
  soundcloud: 'SoundCloud',
  bandcamp: 'Bandcamp',
};

/**
 * As duas linhas de controle.
 *
 * Os icones sao emojis da propria aplicacao — vetores desenhados por nos, os
 * mesmos do painel do Windows. Os do teclado (⏮️ ⏸️) vem coloridos e com
 * estilo de cada sistema; dentro de um botao parecem figurinhas grudadas.
 * Se a subida tiver falhado, caimos neles assim mesmo.
 */
function simbolo(nome, reserva) {
  return emoji(nome) ?? reserva;
}

export function montarBotoes(fila, pausado = false) {
  const tocando = Boolean(fila.atual);
  const temHistorico = (fila.historico?.length ?? 0) > 0;

  return new ActionRowBuilder().addComponents(
    new ButtonBuilder()
      .setCustomId(BOTOES.VOLTAR)
      .setEmoji(simbolo('alfredo_anterior', '⏮️'))
      .setStyle(ButtonStyle.Secondary)
      .setDisabled(!temHistorico),

    new ButtonBuilder()
      .setCustomId(BOTOES.PAUSAR)
      .setEmoji(pausado ? simbolo('alfredo_tocar', '▶️') : simbolo('alfredo_pausar', '⏸️'))
      .setStyle(pausado ? ButtonStyle.Success : ButtonStyle.Secondary)
      .setDisabled(!tocando),

    new ButtonBuilder()
      .setCustomId(BOTOES.PULAR)
      .setEmoji(simbolo('alfredo_proxima', '⏭️'))
      .setStyle(ButtonStyle.Secondary)
      .setDisabled(!tocando),

    new ButtonBuilder()
      .setCustomId(BOTOES.PARAR)
      .setEmoji(simbolo('alfredo_parar', '⏹️'))
      .setStyle(ButtonStyle.Danger)
      .setDisabled(!tocando),

    new ButtonBuilder()
      .setCustomId(BOTOES.FILA)
      .setEmoji(simbolo('alfredo_fila', '📜'))
      .setLabel(t('Fila'))
      .setStyle(ButtonStyle.Secondary),
  );
}

/**
 * Segunda linha: o que muda o jeito de tocar, nao a faixa.
 *
 * Cinco botoes, como a linha de cima, e no mesmo desenho: quatro de icone
 * e um com texto no fim. O Discord dimensiona cada botao pelo rotulo, entao
 * duas linhas com quantidades e formatos diferentes saem tortas — era o que
 * acontecia com "Embaralhar" e "Repetir: tudo" por extenso aqui embaixo.
 *
 * O ultimo e o mostrador de volume: desligado de proposito, porque e
 * leitura, nao botao. Quem mexe no volume sao os dois vizinhos.
 */
export function montarAjustesDoPlayer(fila) {
  const repetir = fila.repetir ?? 'nao';
  const volume = fila.volume ?? 100;

  return new ActionRowBuilder().addComponents(
    new ButtonBuilder()
      .setCustomId(BOTOES.EMBARALHAR)
      .setEmoji(simbolo('alfredo_embaralhar', '\u{1F500}'))
      .setStyle(ButtonStyle.Secondary)
      .setDisabled(fila.faixas.length < 2),

    new ButtonBuilder()
      .setCustomId(BOTOES.REPETIR)
      .setEmoji(
        repetir === 'uma'
          ? simbolo('alfredo_repetir_uma', '\u{1F502}')
          : simbolo('alfredo_repetir', '\u{1F501}'),
      )
      .setStyle(repetir === 'nao' ? ButtonStyle.Secondary : ButtonStyle.Primary),

    new ButtonBuilder()
      .setCustomId(BOTOES.VOLUME_MENOS)
      .setEmoji(simbolo('alfredo_volume_menos', '\u{1F509}'))
      .setStyle(ButtonStyle.Secondary)
      .setDisabled(volume <= VOLUME_MIN),

    new ButtonBuilder()
      .setCustomId(BOTOES.VOLUME_MAIS)
      .setEmoji(simbolo('alfredo_volume_mais', '\u{1F50A}'))
      .setStyle(ButtonStyle.Secondary)
      .setDisabled(volume >= VOLUME_MAX),

    new ButtonBuilder()
      .setCustomId(BOTOES.VOLUME_MOSTRADOR)
      .setLabel(`${volume}%`)
      .setStyle(ButtonStyle.Secondary)
      .setDisabled(true),
  );
}

/**
 * O que o icone de repetir nao diz sozinho.
 *
 * Com o rotulo fora do botao, o modo precisa aparecer em algum lugar; vai
 * na linha do rodape do cartao. Quando nao ha nada para dizer, nao dizemos.
 */
export function estadoEmPalavras(fila) {
  const repetir = fila.repetir ?? 'nao';

  if (repetir === 'uma') return t('Repetindo esta faixa');
  if (repetir === 'todas') return t('Repetindo a fila');

  return null;
}

/**
 * Menu para pular direto para uma faixa da espera, em vez de apertar
 * "proxima" sete vezes.
 */
export function montarMenuDaFila(fila) {
  if (!fila.faixas.length) return null;

  return new ActionRowBuilder().addComponents(
    new StringSelectMenuBuilder()
      .setCustomId(MENU_IR)
      .setPlaceholder(t('Pular para... ({0} na espera)', fila.faixas.length))
      .addOptions(
        fila.faixas.slice(0, 25).map((f, i) => ({
          label: `${i + 1}. ${f.titulo}`.slice(0, 100),
          description:
            [f.pedidoPor ? t('pedido por {0}', f.pedidoPor) : null,
             f.duracao ? formatarDuracao(f.duracao) : null]
              .filter(Boolean)
              .join('  •  ')
              .slice(0, 100) || undefined,
          value: String(i),
        })),
      ),
  );
}

/**
 * O painel pronto para mandar ou editar.
 *
 * Usa Components V2 em vez de embed. A diferenca nao e cosmetica: o embed
 * desenha uma caixa e joga os botoes SOLTOS embaixo dela, que e o que fazia
 * a mensagem parecer um post com reacoes penduradas. No V2 tudo mora dentro
 * de um container com faixa colorida — capa, titulo e controles no mesmo
 * cartao, como um player.
 */
export function corpoDoPainel(fila, pausado = false) {
  const faixa = fila.atual;
  const container = new ContainerBuilder().setAccentColor(pausado ? COR_PAUSADO : COR);

  if (!faixa) {
    container.addTextDisplayComponents(
      new TextDisplayBuilder().setContent(
        t('### Nada tocando\n-# A casa está em silêncio. Peça algo com `/play`.'),
      ),
    );

    return {
      components: [container, montarBotoes(fila, pausado)],
      flags: MessageFlags.IsComponentsV2,
    };
  }

  const titulo = faixa.url
    ? `### [${escaparMarkdown(faixa.titulo, true).slice(0, 200)}](${faixa.url})`
    : `### ${escaparMarkdown(faixa.titulo).slice(0, 200)}`;

  const detalhes =
    '-# ' +
    [
      pausado ? t('Pausado') : t('Tocando agora'),
      faixa.duracao ? formatarDuracao(faixa.duracao) : null,
      NOMES_FONTE[faixa.fonte] ?? faixa.fonte,
      t('pedido por {0}', escaparMarkdown(faixa.pedidoPor ?? t('alguém'))),
    ]
      .filter(Boolean)
      .join(' • ');

  const imagem = capa(faixa.url);

  if (imagem) {
    container.addSectionComponents(
      new SectionBuilder()
        .addTextDisplayComponents(
          new TextDisplayBuilder().setContent(titulo),
          new TextDisplayBuilder().setContent(detalhes),
        )
        .setThumbnailAccessory(new ThumbnailBuilder().setURL(imagem)),
    );
  } else {
    container.addTextDisplayComponents(
      new TextDisplayBuilder().setContent(`${titulo}\n${detalhes}`),
    );
  }

  container.addSeparatorComponents(new SeparatorBuilder().setDivider(true));

  const proxima = fila.faixas[0];

  const rodape = [
    proxima
      ? t('A seguir  ·  {0}', escaparMarkdown(proxima.titulo).slice(0, 120)) +
          (fila.faixas.length > 1 ? t('  ·  +{0} na fila', fila.faixas.length - 1) : '')
      : t('Fim da fila'),
    estadoEmPalavras(fila),
  ].filter(Boolean);

  container.addTextDisplayComponents(
    new TextDisplayBuilder().setContent(`-# ${rodape.join('  ·  ')}`),
  );

  container.addActionRowComponents(montarBotoes(fila, pausado));
  container.addActionRowComponents(montarAjustesDoPlayer(fila));

  const menu = montarMenuDaFila(fila);
  if (menu) container.addActionRowComponents(menu);

  return {
    components: [container],
    flags: MessageFlags.IsComponentsV2,
  };
}

/**
 * Protege o titulo da musica da formatacao do Discord.
 *
 * So o que realmente formata no meio de uma linha: asterisco, sublinhado,
 * crase, til e barra dupla. Escapar tambem `-`, `(`, `)` e `#`, como eu
 * fazia antes, nao protege de nada e deixa as barras a mostra:
 * "Chris Brown \- Gimme That Remix \(Official HD Video\)".
 *
 * Colchete so atrapalha dentro de um link, onde fecharia o texto antes da
 * hora — por isso ele depende de `emLink`.
 */
function escaparMarkdown(texto, emLink = false) {
  const perigosos = emLink ? /([*_`~|[\]\\])/g : /([*_`~|\\])/g;
  return String(texto ?? '').replace(perigosos, '\\$1');
}

/**
 * Mantem um unico painel vivo no canal: edita o que existe, ou manda um novo
 * se o antigo sumiu (alguem apagou, ou o canal mudou).
 */
export async function atualizarPainel(fila, canalTexto, pausado = false) {
  if (!canalTexto) return;

  const corpo = corpoDoPainel(fila, pausado);

  if (fila.painel) {
    try {
      await fila.painel.edit(corpo);
      return;
    } catch {
      fila.painel = null; // sumiu: manda outro abaixo
    }
  }

  // Sem musica, nao nasce player novo. Era o que deixava um "Nada tocando"
  // sobrando no chat depois de um /stop, de um /resume a toa ou do parar
  // pelo painel do Windows: o player tinha acabado de sair e voltava vazio.
  if (!fila.atual) return;

  try {
    fila.painel = await canalTexto.send(corpo);
    anotarPlayer(fila.painel);
  } catch {
    fila.painel = null;
  }
}

/**
 * Um player que nasceu como resposta a um comando (o /agora) passa a ser o
 * player vivo: e ele que as proximas trocas editam, e e ele que a limpeza
 * da proxima abertura procura se o bot cair sem se despedir.
 */
export function adotarPainel(fila, mensagem) {
  fila.painel = mensagem;
  if (mensagem) anotarPlayer(mensagem);
}

export const MENU_ESCOLHA = 'alfredo:escolher';
export const BOTAO_CANCELAR_ESCOLHA = 'alfredo:cancelar-escolha';

/**
 * A lista de resultados de uma busca, para o usuario escolher em vez de
 * receber o primeiro que apareceu.
 *
 * @param {string} termo o que foi pedido
 * @param {Array<{titulo: string, duracao: number, canal: string|null}>} faixas
 */
export function montarEscolha(termo, faixas) {
  const linhas = faixas.map((f, i) => {
    const tempo = f.duracao ? ` \`${formatarDuracao(f.duracao)}\`` : '';
    const canal = f.canal ? ` — ${f.canal}` : '';
    return `**${i + 1}.** ${f.titulo.slice(0, 90)}${tempo}${canal}`;
  });

  const embed = new EmbedBuilder()
    .setColor(COR)
    .setAuthor({ name: t('Qual delas?') })
    .setTitle(termo.slice(0, 250))
    .setDescription(linhas.join('\n'))
    .setFooter({ text: t('Escolha na lista abaixo. Expira em 2 minutos.') });

  const menu = new StringSelectMenuBuilder()
    .setCustomId(MENU_ESCOLHA)
    .setPlaceholder(t('Escolha uma música'))
    .addOptions(
      faixas.map((f, i) => ({
        label: `${i + 1}. ${f.titulo}`.slice(0, 100),
        description: [f.canal, f.duracao ? formatarDuracao(f.duracao) : null]
          .filter(Boolean)
          .join('  •  ')
          .slice(0, 100) || undefined,
        value: String(i),
      })),
    );

  return {
    embeds: [embed],
    components: [
      new ActionRowBuilder().addComponents(menu),
      new ActionRowBuilder().addComponents(
        new ButtonBuilder()
          .setCustomId(BOTAO_CANCELAR_ESCOLHA)
          .setLabel(t('Deixa pra lá'))
          .setStyle(ButtonStyle.Secondary),
      ),
    ],
  };
}

/**
 * O painel reduzido a uma linha, para quando ele sai de cena.
 *
 * Nao da para simplesmente apagar os componentes: uma mensagem Components V2
 * sem componente nenhum e invalida, e o Discord recusa a edicao. Entao ela
 * vira um container de uma linha so.
 */
export function despedida(texto) {
  return {
    components: [
      new ContainerBuilder()
        .setAccentColor(COR_PAUSADO)
        .addTextDisplayComponents(new TextDisplayBuilder().setContent(`-# ${texto}`)),
    ],
    flags: MessageFlags.IsComponentsV2,
  };
}

/**
 * Tira o player do chat quando a musica acaba.
 *
 * Apaga, em vez de deixar um "Painel encerrado." para tras: a cada sessao
 * sobrava uma dessas, e o canal virava um cemiterio de players. As
 * respostas aos comandos de quem pediu ficam; o player e so um controle,
 * e controle sem musica nao tem o que mostrar.
 *
 * Apagar a propria mensagem nao pede permissao nenhuma. Se mesmo assim
 * falhar, sobra a despedida de uma linha, como antes.
 */
export async function aposentarPainel(fila, texto = t('Painel encerrado.')) {
  const mensagem = fila.painel;
  fila.painel = null;
  esquecerPlayer();

  if (!mensagem) return;

  await apagarOuDespedir(mensagem, texto);
}

/** Apaga a mensagem do player; se nao der, deixa a linha de despedida. */
export async function apagarOuDespedir(mensagem, texto = t('Painel encerrado.')) {
  try {
    await mensagem.delete();
  } catch {
    await mensagem.edit(despedida(texto)).catch(() => {});
  }
}

/**
 * Ao ligar: apaga os players que ficaram de sessoes anteriores.
 *
 * Duas fontes. O registro do ultimo player vivo, para quando o bot caiu sem
 * se despedir. E uma varredura das ultimas mensagens desse canal (e do canal
 * de sistema do servidor), atras de players e de "Painel encerrado." que
 * versoes antigas deixavam. So mensagens do proprio bot no formato do
 * player (Components V2) — as respostas aos comandos sao embeds comuns e
 * ficam onde estao.
 */
export async function limparPlayersAntigos(client) {
  const canais = new Map();
  const registro = lerRegistro();

  if (registro?.canal) {
    const canal = await client.channels.fetch(registro.canal).catch(() => null);
    if (canal) canais.set(canal.id, canal);
  }

  for (const guild of client.guilds.cache.values()) {
    if (guild.systemChannel) canais.set(guild.systemChannel.id, guild.systemChannel);
  }

  let apagados = 0;

  for (const canal of canais.values()) {
    if (!canal.isTextBased?.() || !canal.messages) continue;

    const recentes = await canal.messages.fetch({ limit: 100 }).catch(() => null);
    if (!recentes) continue;

    for (const m of recentes.values()) {
      if (m.author?.id !== client.user.id) continue;
      if (!m.flags?.has(MessageFlags.IsComponentsV2)) continue;

      await m.delete().then(() => apagados++).catch(() => {});
    }
  }

  esquecerPlayer();

  if (apagados) console.log(t('Limpei {0} player(s) antigo(s) do chat.', apagados));
}
