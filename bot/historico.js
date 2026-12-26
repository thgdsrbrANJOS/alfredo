// O que ja tocou, guardado entre uma sessao e outra.
//
// Nao confundir com `fila.historico`, que vive na memoria e existe so para
// o botao de voltar: aquele morre quando o bot reinicia e guarda a faixa
// inteira. Este e uma lista curta em disco, com o minimo para reconhecer e
// pedir de novo, que e o que o painel mostra.
//
// A gravacao e adiada: uma musica de tres minutos nao justifica escrever em
// disco no instante em que comeca, e varias entrando juntas viram uma
// escrita so.

import { readFileSync, writeFileSync } from 'node:fs';
import { arquivoDeDados } from './dados.js';
import { t } from './idioma.js';

const ARQUIVO = arquivoDeDados('historico.json');

/** Depois disto, as mais velhas caem. */
const TETO = 200;

const ESPERA_MS = 5000;

/** @type {{titulo: string, url: string|null, duracao: number, pedidoPor: string|null, quando: number}[]|null} */
let lista = null;
let timer = null;

function carregar() {
  if (lista) return lista;

  try {
    const lido = JSON.parse(readFileSync(ARQUIVO, 'utf8'));
    lista = Array.isArray(lido) ? lido : [];
  } catch {
    lista = []; // primeira vez, ou arquivo estragado: comeca limpo
  }

  return lista;
}

function gravarDepois() {
  if (timer) return;

  timer = setTimeout(() => {
    timer = null;

    try {
      writeFileSync(ARQUIVO, JSON.stringify(lista ?? [], null, 2));
    } catch (erro) {
      console.error(t('Não consegui gravar o histórico: {0}', erro.message));
    }
  }, ESPERA_MS);

  // Sem isto um temporizador de cinco segundos seguraria o processo inteiro
  // na hora de sair.
  timer.unref?.();
}

/**
 * Anota uma faixa que comecou a tocar.
 *
 * Repetir a mesma musica em seguida nao vira duas linhas: a de cima sobe
 * para agora, que e o que alguem olhando a lista espera ver.
 */
export function anotar(faixa) {
  if (!faixa?.titulo) return;

  const todas = carregar();
  const url = faixa.url ?? null;
  const primeira = todas[0];

  if (primeira && url && primeira.url === url) {
    primeira.quando = Date.now();
  } else {
    todas.unshift({
      titulo: faixa.titulo,
      url,
      duracao: faixa.duracao ?? 0,
      pedidoPor: faixa.pedidoPor ?? null,
      quando: Date.now(),
    });

    if (todas.length > TETO) todas.length = TETO;
  }

  gravarDepois();
}

/** Grava ja o que estiver esperando: o bot vai sair. */
export function gravarAgora() {
  if (!timer) return;

  clearTimeout(timer);
  timer = null;

  try {
    writeFileSync(ARQUIVO, JSON.stringify(lista ?? [], null, 2));
  } catch (erro) {
    console.error(t('Não consegui gravar o histórico: {0}', erro.message));
  }
}

/** As mais recentes primeiro. */
export function listar(quantas = 50) {
  return carregar().slice(0, Math.max(1, Math.min(TETO, quantas)));
}

/** Apaga tudo, na hora — aqui adiar seria deselegante. */
export function limpar() {
  lista = [];

  clearTimeout(timer);
  timer = null;

  try {
    writeFileSync(ARQUIVO, '[]');
    return true;
  } catch (erro) {
    console.error(t('Não consegui limpar o histórico: {0}', erro.message));
    return false;
  }
}
