// A voz do Alfredo.
//
// Ele nao e um utilitario que responde "OK". E o mordomo da casa desde 2020,
// quando todo mundo se trancou e passou a se encontrar aqui para jogar. A casa
// e o servidor. Os moradores sao voces. Ele cuida da musica desde entao.
//
// Regra ao escrever frases novas: ele e seco, cordial e tem humor de quem ja
// viu de tudo. Nunca efusivo, nunca com emoji espalhado, nunca bajulador.

import { EH_INGLES } from './idioma.js';

const ANO_DA_CASA = 2020;

/** Sorteia um item. */
function sortear(lista) {
  return lista[Math.floor(Math.random() * lista.length)];
}

/** Sorteia e formata, trocando {chave} pelos valores dados. */
export function fala(grupo, valores = {}) {
  const lista = (EH_INGLES ? FRASES_EN[grupo] : null) ?? FRASES[grupo] ?? ['...'];
  const texto = sortear(lista);
  return texto.replace(/\{(\w+)\}/g, (_, chave) =>
    valores[chave] !== undefined ? String(valores[chave]) : `{${chave}}`,
  );
}

export const FRASES = {
  // ---------------------------------------------------------------- servico
  preparando: [
    'Pois não. Preparando **{titulo}**.',
    'Imediatamente. **{titulo}** já vem.',
    'Com prazer. Buscando **{titulo}**.',
    'Já estava na hora de alguém pedir música. **{titulo}**, então.',
    'Muito bem. **{titulo}**, servida a seguir.',
  ],

  enfileirada: [
    'Anotado: **{titulo}**. Posição {posicao} na fila.',
    '**{titulo}** fica para daqui a pouco, em {posicao}º lugar.',
    'Na lista, posição {posicao}: **{titulo}**.',
    'Tomo nota. **{titulo}**, {posicao}ª da fila.',
  ],

  pulando: [
    'Pulando.',
    'Como queira. Próxima.',
    'Entendido, essa não agradou.',
    'Adiante, então.',
  ],

  voltando: [
    'Voltando à anterior.',
    'De volta, pois não.',
    'Novamente, então. Não me custa nada.',
  ],

  pausado: [
    'Pausado. Aguardo.',
    'Silêncio, então. Estarei aqui.',
    'Como queira. Fico de prontidão.',
  ],

  retomando: [
    'Retomando.',
    'Continuando de onde paramos.',
    'Com prazer. De volta à música.',
  ],

  nadaTocando: [
    'Não há nada tocando no momento.',
    'A casa está em silêncio.',
    'Nenhuma música em andamento, receio.',
  ],

  filaVazia: [
    'A fila está vazia.',
    'Nada mais aguardando. Peça algo.',
    'Lista limpa, senhor.',
  ],

  encerrando: [
    'Fila limpa. Com licença.',
    'Encerro por aqui, então. Chamem quando precisarem.',
    'Muito bem. Volto a cuidar da casa.',
  ],

  saindoOcioso: [
    'Ninguém mais pedindo nada. Volto aos meus afazeres.',
    'Silêncio prolongado. Estarei pela casa, se precisarem.',
    'Saio do canal para não atrapalhar. Chamem quando quiserem.',
  ],

  semPermissaoCanal: [
    'Não tenho permissão de entrar ou falar nesse canal.',
    'Essa porta está trancada para mim. Fale com quem administra a casa.',
  ],

  entreNoCanal: [
    'Entre em um canal de voz primeiro, por favor.',
    'Preciso saber onde servir. Entre em um canal de voz.',
    'Difícil tocar para uma sala vazia. Entre na voz primeiro.',
  ],

  naoAchei: [
    'Não consegui achar isso.',
    'Procurei e não encontrei. Tente escrever de outro jeito.',
    'Nada encontrado com esse pedido.',
  ],

  recusado: [
    'Perdão, mas não atendo a pedidos seus.',
    'Receio que não. Fale com quem administra a casa.',
  ],

  // ------------------------------------------------------- vida na casa
  chegouNaVoz: [
    'Boa noite, {nome}. A casa estava quieta demais.',
    '{nome} chegou. Já estava na hora.',
    'Bem-vindo de volta, {nome}.',
    '{nome}. Posso servir alguma coisa?',
    'Ah, {nome}. Pensei que tinha me esquecido desta casa.',
    'Chegou cedo hoje, {nome}.',
  ],

  // Respostas do /alfredo: memoria, casa, pandemia, rotina.
  conversa: [
    'Estou nesta casa desde {ano}. Chegaram todos de uma vez, sem poder sair de lugar nenhum, e ficaram.',
    'Lembro bem de {ano}. O mundo fechou as portas e vocês abriram esta aqui.',
    'Cuido da música, das horas e do silêncio. O resto é com vocês.',
    'Já vi esta casa cheia de madrugada e vazia de domingo à tarde. Prefiro a primeira.',
    'Não, não durmo. Alguém precisa ficar acordado caso apareçam de madrugada.',
    'Servi em casas maiores. Nenhuma com gente melhor, se me permite.',
    'Minha função é simples: quando alguém chega, há música. Faço isso desde {ano}.',
    'Houve uma época em que vocês vinham para cá porque não havia para onde ir. Hoje vêm porque querem. Gosto mais assim.',
    'A prataria está lustrada, os canais arrumados. Peça uma música.',
    'Tenho boa memória para músicas e péssima para desaforos. Conveniente.',
  ],

  // Frases de presenca (o "jogando/ouvindo" embaixo do nome dele)
  presenca: [
    'cuidando da casa',
    'lustrando a prataria',
    'de guarda na portaria',
    'conferindo os canais',
    `desde ${ANO_DA_CASA} por aqui`,
    'esperando alguém chegar',
    'passando um café',
    'arrumando a sala',
  ],
};

/**
 * As mesmas falas, em ingles. Mesmo tom: seco, cordial, mordomo que ja viu
 * de tudo. Grupo que faltar aqui sai em portugues.
 */
export const FRASES_EN = {
  preparando: [
    'Certainly. Preparing **{titulo}**.',
    'At once. **{titulo}** is on its way.',
    'With pleasure. Fetching **{titulo}**.',
    'About time someone asked for music. **{titulo}**, then.',
    'Very well. **{titulo}**, served next.',
  ],

  enfileirada: [
    'Noted: **{titulo}**. Position {posicao} in the queue.',
    '**{titulo}** will be along shortly, in place {posicao}.',
    'On the list, position {posicao}: **{titulo}**.',
    'Duly noted. **{titulo}**, number {posicao} in the queue.',
  ],

  pulando: [
    'Skipping.',
    'As you wish. Next.',
    'Understood, that one did not please.',
    'Onward, then.',
  ],

  voltando: [
    'Back to the previous one.',
    'Back we go, certainly.',
    'Once more, then. It costs me nothing.',
  ],

  pausado: [
    'Paused. I shall wait.',
    'Silence, then. I will be here.',
    'As you wish. Standing by.',
  ],

  retomando: [
    'Resuming.',
    'Picking up where we left off.',
    'With pleasure. Back to the music.',
  ],

  nadaTocando: [
    'Nothing is playing at the moment.',
    'The house is quiet.',
    'No music under way, I am afraid.',
  ],

  filaVazia: [
    'The queue is empty.',
    'Nothing else waiting. Ask for something.',
    'A clean list, sir.',
  ],

  encerrando: [
    'Queue cleared. If you will excuse me.',
    'I shall stop here, then. Call when you need me.',
    'Very well. Back to looking after the house.',
  ],

  saindoOcioso: [
    'No one asking for anything. Back to my duties.',
    'A long silence. I will be about the house, should you need me.',
    'Leaving the channel so as not to be in the way. Call whenever you like.',
  ],

  semPermissaoCanal: [
    'I am not allowed to join or speak in that channel.',
    'That door is locked to me. Speak to whoever runs the house.',
  ],

  entreNoCanal: [
    'Please join a voice channel first.',
    'I need to know where to serve. Join a voice channel.',
    'Hard to play for an empty room. Join voice first.',
  ],

  naoAchei: [
    'I could not find that.',
    'I looked and found nothing. Try wording it differently.',
    'Nothing found for that request.',
  ],

  recusado: [
    'My apologies, but I do not take requests from you.',
    'I am afraid not. Speak to whoever runs the house.',
  ],

  chegouNaVoz: [
    'Good evening, {nome}. The house was far too quiet.',
    '{nome} has arrived. About time.',
    'Welcome back, {nome}.',
    '{nome}. May I get you anything?',
    'Ah, {nome}. I thought you had forgotten this house.',
    'Early today, {nome}.',
  ],

  conversa: [
    'I have been in this house since {ano}. Everyone arrived at once, with nowhere else to go, and stayed.',
    'I remember {ano} well. The world shut its doors and you opened this one.',
    'I look after the music, the hours and the silence. The rest is up to you.',
    'I have seen this house full at dawn and empty on Sunday afternoons. I prefer the former.',
    'No, I do not sleep. Someone has to stay up in case you turn up at dawn.',
    'I have served in larger houses. None with better people, if I may say so.',
    'My job is simple: when someone arrives, there is music. I have done it since {ano}.',
    'There was a time you came here because there was nowhere else to go. Now you come because you want to. I like it better this way.',
    'The silver is polished, the channels in order. Ask for a song.',
    'I have a good memory for songs and a terrible one for insults. Convenient.',
  ],

  presenca: [
    'looking after the house',
    'polishing the silver',
    'on guard at the door',
    'checking the channels',
    `around here since ${ANO_DA_CASA}`,
    'waiting for someone to arrive',
    'brewing some coffee',
    'tidying the living room',
  ],
};

/** O ano em que a casa abriu, para quem quiser citar. */
export const ANO = ANO_DA_CASA;

/**
 * Status do Discord. Quando ha musica, mostra a musica; quando nao ha,
 * mostra um afazer da casa, trocado de tempos em tempos.
 * @param {import('discord.js').Client} client
 * @param {() => string|null} musicaAtual funcao que devolve o titulo tocando
 */
export function manterPresenca(client, musicaAtual) {
  const atualizar = () => {
    try {
      const titulo = musicaAtual();

      if (titulo) {
        client.user.setPresence({
          status: 'online',
          activities: [{ name: titulo, type: 2 }], // 2 = Ouvindo
        });
      } else {
        client.user.setPresence({
          status: 'idle',
          activities: [{ name: sortear(EH_INGLES ? FRASES_EN.presenca : FRASES.presenca), type: 3 }], // 3 = Assistindo
        });
      }
    } catch {
      // presenca e enfeite: nunca deve derrubar o bot
    }
  };

  atualizar();
  const timer = setInterval(atualizar, 90_000);
  timer.unref?.();
  return { atualizar, parar: () => clearInterval(timer) };
}

/**
 * Controla com que frequencia o Alfredo fala sozinho, para nao virar praga.
 * Guarda o ultimo instante por chave (por pessoa, por canal...).
 */
export function criarLimitador(intervaloMs) {
  const ultimos = new Map();

  return function podeFalar(chave) {
    const agora = Date.now();
    const ultimo = ultimos.get(chave) ?? 0;
    if (agora - ultimo < intervaloMs) return false;
    ultimos.set(chave, agora);
    return true;
  };
}
