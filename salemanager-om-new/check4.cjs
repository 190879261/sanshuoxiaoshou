const fs = require('fs');
const { parse, compileScript } = require('@vue/compiler-sfc');

const f = 'apps/app1/src/components/ChooseProductInfoSingle/index.vue';
const content = fs.readFileSync(f, 'utf8');

console.log('=== RAW FILE (lines 155-165) ===');
const lines = content.split(/\r?\n/);
for (let i = 154; i < 165; i++) {
  console.log('L' + (i+1) + ': [' + lines[i] + ']');
}

console.log('\n=== What parse() gives ===');
const { descriptor } = parse(content, { filename: f });
console.log('scriptSetup content (lines 155-165):');
const scriptLines = descriptor.scriptSetup.content.split(/\r?\n/);
for (let i = 154; i < Math.min(165, scriptLines.length); i++) {
  console.log('L' + (i+1) + ': [' + scriptLines[i] + ']');
}

console.log('\n=== Line 158 byte-by-byte ===');
const l158 = lines[157];
for (let i = 0; i < l158.length; i++) {
  const c = l158.charCodeAt(i);
  const ch = c >= 32 && c <= 126 ? l158[i] : '.';
  process.stdout.write('0x' + c.toString(16) + '(' + ch + ') ');
}
console.log('');