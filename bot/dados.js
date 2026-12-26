// Onde o bot pode escrever.
//
// Depois que o Alfredo passou a ser instalado em Arquivos de Programas, a
// pasta do codigo virou somente leitura para quem nao e administrador. Todo
// arquivo que o bot cria enquanto roda mora aqui, na pasta do usuario, do
// lado do cofre do token que o painel escreve.

import { mkdirSync } from 'node:fs';
import { homedir } from 'node:os';
import { join } from 'node:path';

export const PASTA_DADOS =
  process.platform === 'win32'
    ? join(process.env.APPDATA || join(homedir(), 'AppData', 'Roaming'), 'Alfredo')
    : join(process.env.XDG_CONFIG_HOME || join(homedir(), '.config'), 'alfredo');

/** O caminho de um arquivo nosso, com a pasta ja criada. */
export function arquivoDeDados(nome) {
  try {
    mkdirSync(PASTA_DADOS, { recursive: true });
  } catch {
    // Sem pasta de dados o bot ainda toca musica; so nao guarda marcador.
  }

  return join(PASTA_DADOS, nome);
}
