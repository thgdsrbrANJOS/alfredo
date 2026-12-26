// Configuracao em uma pergunta so.
//
//   npm run setup
//
// Voce cola o token. O resto (ID da aplicacao, link de convite) sai daqui;
// o servidor e o dono o proprio bot descobre sozinho na primeira execucao.

import { createInterface } from 'node:readline/promises';
import { stdin, stdout } from 'node:process';
import { copyFile } from 'node:fs/promises';
import { existeEnv, salvarNoEnv, idDoToken, linkDeConvite } from './env-file.js';

const risco = '-'.repeat(68);

console.log(`\n${risco}\n  Configuracao do Alfredo\n${risco}\n`);

console.log('Antes de continuar, abra isto no navegador:\n');
console.log('  https://discord.com/developers/applications\n');
console.log('  1. New Application  ->  nome: Alfredo');
console.log('  2. Aba Bot  ->  Reset Token  ->  copie o token');
console.log('  3. Aba Bot  ->  DESLIGUE a opcao "Public Bot"');
console.log('     (assim so voce consegue convidar o Alfredo)\n');
console.log(risco);
console.log('O token e a senha do bot. Ele vai direto para o arquivo .env,');
console.log('que esta no .gitignore e nao sai desta pasta.');
console.log(`${risco}\n`);

const leitor = createInterface({ input: stdin, output: stdout });

let token = '';
let clientId = null;

while (!clientId) {
  try {
    token = (await leitor.question('Cole o token do bot e aperte Enter:\n> ')).trim();
  } catch {
    console.log('\nConfiguracao cancelada. Nada foi gravado.');
    leitor.close();
    process.exit(1);
  }

  if (!token) {
    console.log('\nNada colado. Tente de novo.\n');
    continue;
  }

  clientId = idDoToken(token);

  if (!clientId) {
    console.log('\nIsso nao parece um token de bot.');
    console.log('Um token tem tres partes separadas por ponto, mais ou menos assim:');
    console.log('  (três blocos de letras e números separados por pontos, com uns 70 caracteres)');
    console.log('Confira se copiou inteiro, da aba Bot -> Reset Token.\n');
  }
}

if (!(await existeEnv())) {
  await copyFile('.env.example', '.env');
}

await salvarNoEnv({ TOKEN: token, CLIENT_ID: clientId });

leitor.close();

const convite = linkDeConvite(clientId);

console.log(`\n${risco}`);
console.log('  Pronto. Token guardado no .env.');
console.log(`  ID da aplicacao: ${clientId}  (tirado do proprio token)`);
console.log(`${risco}\n`);
console.log('Agora falta so uma coisa sua. Abra este link e escolha seu servidor:\n');
console.log(`  ${convite}\n`);
console.log('Depois ligue o Alfredo:\n');
console.log('  npm start\n');
console.log('Na primeira vez que ele entrar no servidor, ele anota sozinho qual e');
console.log('o servidor e quem e o dono. Voce nao precisa copiar mais nenhum ID.\n');
