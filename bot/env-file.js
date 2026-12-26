// Leitura e escrita do .env preservando comentarios e ordem das linhas.
import { readFile, writeFile, access } from 'node:fs/promises';
import { existsSync } from 'node:fs';
import { arquivoDeDados } from './dados.js';

// Um .env ao lado do codigo manda, porque e o que o desenvolvedor espera.
// Sem ele, escrevemos na pasta de dados do usuario: instalado em Arquivos
// de Programas, a pasta do codigo e somente leitura. O index.js le as duas.
const ARQUIVO = existsSync('.env') ? '.env' : arquivoDeDados('.env');

export async function existeEnv() {
  try {
    await access(ARQUIVO);
    return true;
  } catch {
    return false;
  }
}

export async function lerEnv() {
  try {
    return await readFile(ARQUIVO, 'utf8');
  } catch {
    return '';
  }
}

/**
 * Grava chaves no .env. Chaves que ja existem sao atualizadas no lugar,
 * preservando comentarios; as novas vao para o fim.
 * @param {Record<string, string>} valores
 */
export async function salvarNoEnv(valores) {
  let texto = await lerEnv();
  const linhas = texto.split(/\r?\n/);

  for (const [chave, valor] of Object.entries(valores)) {
    const limpo = String(valor ?? '');
    const indice = linhas.findIndex((l) => new RegExp(`^\\s*${chave}\\s*=`).test(l));

    if (indice !== -1) {
      linhas[indice] = `${chave}=${limpo}`;
    } else {
      if (linhas.length && linhas[linhas.length - 1] !== '') linhas.push('');
      linhas.push(`${chave}=${limpo}`);
    }
  }

  await writeFile(ARQUIVO, linhas.join('\n'), 'utf8');
}

/**
 * O ID da aplicacao vem dentro do proprio token: a primeira parte e o ID
 * do usuario do bot em base64url. Assim o usuario nao precisa copiar
 * o Application ID separado.
 * @param {string} token
 * @returns {string|null}
 */
export function idDoToken(token) {
  const primeiraParte = String(token || '').split('.')[0];
  if (!primeiraParte) return null;

  try {
    const id = Buffer.from(primeiraParte, 'base64url').toString('utf8');
    return /^\d{17,20}$/.test(id) ? id : null;
  } catch {
    return null;
  }
}

/** Permissoes minimas: ver canal, mandar mensagem, embutir link, conectar, falar. */
export const PERMISSOES = 1024 + 2048 + 16384 + 1048576 + 2097152; // 3165184

export function linkDeConvite(clientId) {
  return (
    'https://discord.com/oauth2/authorize' +
    `?client_id=${clientId}` +
    `&permissions=${PERMISSOES}` +
    '&scope=bot%20applications.commands'
  );
}
