// Define a foto de perfil do bot pela API, sem precisar abrir o Developer Portal.
//
//   npm run avatar:set                 -> usa avatar.png
//   npm run avatar:set -- outra.png    -> usa outro arquivo
//   npm run avatar:set -- avatar.png --nome Alfredo   -> troca tambem o nome
//
// O Discord limita trocas de avatar e de nome a poucas por hora. Se vier erro
// de rate limit, espere um pouco e rode de novo.

import 'dotenv/config';
import { readFile, stat } from 'node:fs/promises';
import { extname } from 'node:path';
import { Client, GatewayIntentBits } from 'discord.js';

const FORMATOS = ['.png', '.jpg', '.jpeg', '.gif'];
const LIMITE_BYTES = 10 * 1024 * 1024;

const argumentos = process.argv.slice(2);
const indiceNome = argumentos.indexOf('--nome');
const nomeNovo = indiceNome !== -1 ? argumentos[indiceNome + 1] : null;
const arquivo = argumentos.find((a) => !a.startsWith('--') && a !== nomeNovo) ?? 'avatar.png';

const { TOKEN } = process.env;

if (!TOKEN) {
  console.error('Faltando TOKEN no .env.');
  process.exit(1);
}

if (!FORMATOS.includes(extname(arquivo).toLowerCase())) {
  console.error(
    `O Discord nao aceita "${extname(arquivo) || 'arquivo sem extensao'}" como avatar.`,
  );
  console.error(`Use um destes: ${FORMATOS.join(', ')}.`);
  process.exit(1);
}

let info;
try {
  info = await stat(arquivo);
} catch {
  console.error(`Nao achei o arquivo "${arquivo}".`);
  process.exit(1);
}

if (info.size > LIMITE_BYTES) {
  console.error(`"${arquivo}" tem ${(info.size / 1024 / 1024).toFixed(1)} MB. O limite e 10 MB.`);
  process.exit(1);
}

const imagem = await readFile(arquivo);

const client = new Client({ intents: [GatewayIntentBits.Guilds] });

client.once('clientReady', async () => {
  try {
    await client.user.setAvatar(imagem);
    console.log(`Avatar atualizado a partir de "${arquivo}" (${(info.size / 1024).toFixed(1)} KB).`);

    if (nomeNovo) {
      await client.user.setUsername(nomeNovo);
      console.log(`Nome alterado para "${nomeNovo}".`);
    }

    console.log('Pronto. Pode levar alguns minutos para o Discord atualizar o cache.');
  } catch (e) {
    if (e.status === 429) {
      console.error('Rate limit do Discord: espere alguns minutos e tente de novo.');
    } else {
      console.error('Nao consegui atualizar:', e.message);
    }
    process.exitCode = 1;
  } finally {
    await client.destroy();
  }
});

client.login(TOKEN).catch((e) => {
  console.error('Login falhou:', e.message);
  process.exit(1);
});
