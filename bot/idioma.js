// O idioma do Alfredo.
//
// O painel passa IDIOMA=pt ou IDIOMA=en ao ligar o bot, conforme os Ajustes
// (ou o idioma do Windows). Rodando sozinho, sem painel, vale o idioma do
// sistema: portugues so se ele estiver em portugues.
//
// O texto em portugues e a chave: t('Nao achei **{0}**.', titulo). Frase sem
// traducao sai em portugues, em vez de sumir.

import { EM_INGLES } from './ingles.js';

function doSistema() {
  try {
    return Intl.DateTimeFormat().resolvedOptions().locale;
  } catch {
    return 'en-US';
  }
}

const pedido = (process.env.IDIOMA || doSistema()).toLowerCase();

/** 'pt' ou 'en'. */
export const IDIOMA = pedido.startsWith('pt') ? 'pt' : 'en';
export const EH_INGLES = IDIOMA === 'en';

/**
 * O que mandar no Accept-Language. Segue o idioma escolhido e a regiao da
 * maquina, em vez de fingir que todo mundo esta no Brasil.
 */
export const ACCEPT_LANGUAGE = (() => {
  const local = doSistema();
  const principal = EH_INGLES
    ? (local.toLowerCase().startsWith('en') ? local : 'en-US')
    : (local.toLowerCase().startsWith('pt') ? local : 'pt-BR');
  const base = principal.split('-')[0];
  return base === 'en' ? `${principal},en;q=0.9` : `${principal},${base};q=0.9,en;q=0.8`;
})();

/** A frase no idioma do Alfredo, com {0}, {1}... preenchidos. */
export function t(pt, ...valores) {
  const base = EH_INGLES ? (EM_INGLES[pt] ?? pt) : pt;
  return base.replace(/\{(\d+)\}/g, (todo, i) =>
    valores[Number(i)] !== undefined ? String(valores[Number(i)]) : todo,
  );
}
