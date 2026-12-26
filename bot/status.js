// Servidor local de status e controle.
//
// E por aqui que o painel em C# conversa com o bot: le o que esta tocando e
// manda pausar, pular, voltar. Escuta SO em 127.0.0.1, entao nada fora desta
// maquina alcanca. Tambem faz o papel de trava de instancia unica: se a porta
// ja estiver ocupada, e porque outro Alfredo esta no ar.

import { createServer } from 'node:http';
import { t } from './idioma.js';

export const PORTA = 49731;

/**
 * @param {object} opcoes
 * @param {() => object} opcoes.lerStatus
 * @param {(acao: string, valor?: string) => Promise<{ok: boolean, mensagem?: string}>} opcoes.executar
 * @param {() => void} opcoes.aoDesligar
 */
export function iniciarServidorStatus({ lerStatus, executar, aoDesligar }) {
  const servidor = createServer(async (req, res) => {
    // Nada de CORS: isto nao e para navegador, e para o app local.
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    res.setHeader('Cache-Control', 'no-store');

    try {
      if (req.method === 'GET' && req.url === '/status') {
        res.writeHead(200);
        res.end(JSON.stringify(lerStatus()));
        return;
      }

      if (req.method === 'POST' && req.url === '/acao') {
        const corpo = await lerCorpo(req);
        const acao = String(corpo.acao || '');
        const valor = corpo.valor == null ? undefined : String(corpo.valor);

        if (acao === 'desligar') {
          res.writeHead(200);
          res.end(JSON.stringify({ ok: true, mensagem: 'desligando' }));
          setTimeout(() => aoDesligar(), 150);
          return;
        }

        const resultado = await executar(acao, valor);
        res.writeHead(resultado.ok ? 200 : 400);
        res.end(JSON.stringify(resultado));
        return;
      }

      res.writeHead(404);
      res.end(JSON.stringify({ ok: false, mensagem: t('rota desconhecida') }));
    } catch (e) {
      res.writeHead(500);
      res.end(JSON.stringify({ ok: false, mensagem: e.message }));
    }
  });

  return new Promise((resolve, reject) => {
    servidor.once('error', (e) => {
      if (e.code === 'EADDRINUSE') {
        reject(
          Object.assign(new Error(t('O Alfredo já está rodando nesta máquina.')), {
            jaRodando: true,
          }),
        );
      } else {
        reject(e);
      }
    });

    servidor.listen(PORTA, '127.0.0.1', () => {
      servidor.unref();
      resolve(servidor);
    });
  });
}

function lerCorpo(req) {
  return new Promise((resolve, reject) => {
    let dados = '';
    req.on('data', (p) => {
      dados += p;
      if (dados.length > 10_000) {
        req.destroy();
        reject(new Error(t('corpo grande demais')));
      }
    });
    req.on('end', () => {
      if (!dados.trim()) return resolve({});
      try {
        resolve(JSON.parse(dados));
      } catch {
        reject(new Error(t('JSON inválido')));
      }
    });
    req.on('error', reject);
  });
}
