// Gera os ícones do Windows (bot/avatar.ico e painel/Recursos/alfredo.ico) a
// partir do retrato oficial, painel/Recursos/alfredo.png.
//
//   npm run icone
//
// Um .ico pode conter um PNG inteiro dentro (suportado desde o Windows Vista),
// entao basta montar o cabecalho de 22 bytes na frente do PNG.
import { readFile, writeFile } from 'node:fs/promises';
import sharp from 'sharp';

const TAMANHOS = [256, 128, 64, 48, 32, 16];

const ORIGEM = '../painel/Recursos/alfredo.png';
const svg = await readFile(ORIGEM);

/**
 * Mascara de quadrado com cantos arredondados, na proporcao que o Windows 11
 * usa nos seus proprios icones: raio de cerca de 1/5 do lado.
 *
 * Nos tamanhos pequenos o raio encolhe junto, senao 16x16 vira uma bolinha.
 */
function mascara(lado) {
  const raio = Math.max(2, Math.round(lado * 0.2));
  return Buffer.from(
    `<svg width="${lado}" height="${lado}" xmlns="http://www.w3.org/2000/svg">` +
      `<rect width="${lado}" height="${lado}" rx="${raio}" ry="${raio}" fill="#fff"/>` +
      `</svg>`,
  );
}

const imagens = await Promise.all(
  TAMANHOS.map((lado) =>
    sharp(svg)
      .resize(lado, lado, { fit: 'cover', position: 'top' })
      // 'dest-in' guarda o que esta dentro da mascara e joga fora o resto:
      // e o que arredonda os cantos deixando-os transparentes de verdade.
      .composite([{ input: mascara(lado), blend: 'dest-in' }])
      .png({ compressionLevel: 9 })
      .toBuffer()
      .then((dados) => ({ lado, dados })),
  ),
);

const CABECALHO = 6;
const ENTRADA = 16;
const inicioDados = CABECALHO + ENTRADA * imagens.length;

const dir = Buffer.alloc(CABECALHO);
dir.writeUInt16LE(0, 0); // reservado
dir.writeUInt16LE(1, 2); // 1 = icone
dir.writeUInt16LE(imagens.length, 4);

const entradas = [];
let deslocamento = inicioDados;

for (const { lado, dados } of imagens) {
  const e = Buffer.alloc(ENTRADA);
  e.writeUInt8(lado >= 256 ? 0 : lado, 0); // 0 significa 256
  e.writeUInt8(lado >= 256 ? 0 : lado, 1);
  e.writeUInt8(0, 2); // paleta
  e.writeUInt8(0, 3); // reservado
  e.writeUInt16LE(1, 4); // planos
  e.writeUInt16LE(32, 6); // bits por pixel
  e.writeUInt32LE(dados.length, 8);
  e.writeUInt32LE(deslocamento, 12);
  entradas.push(e);
  deslocamento += dados.length;
}

const ico = Buffer.concat([dir, ...entradas, ...imagens.map((i) => i.dados)]);
await writeFile('avatar.ico', ico);
await writeFile('../painel/Recursos/alfredo.ico', ico);

console.log(
  `Ícones gerados: ${imagens.length} tamanhos (${TAMANHOS.join(', ')}), ` +
    `${(ico.length / 1024).toFixed(1)} KB`,
);
