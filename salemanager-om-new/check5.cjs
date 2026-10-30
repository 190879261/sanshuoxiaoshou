const fs = require('fs');
const { parse } = require('@vue/compiler-sfc');

const f = 'apps/app1/src/components/ChooseProductInfoSingle/index.vue';
const content = fs.readFileSync(f, 'utf8');

// Line 158
const lines = content.split(/\r?\n/);
const l158 = lines[157];
console.log('Line 158 raw JSON:', JSON.stringify(l158));

console.log('Has "row, true":', l158.includes('row, true'));
console.log('Has "row true":', l158.includes('row true'));

// Now check what parse() sees
const { descriptor } = parse(content, { filename: f });
const scriptContent = descriptor.scriptSetup.content;
const scriptLines = scriptContent.split(/\r?\n/);
const s158 = scriptLines[157];
console.log('\nParse line 158 JSON:', JSON.stringify(s158));
console.log('Parse has "row, true":', s158.includes('row, true'));
console.log('Parse has "row true":', s158.includes('row true'));

// Also dump all lines that have toggleRowSelection
console.log('\n=== All toggleRowSelection lines ===');
for (let i = 0; i < lines.length; i++) {
  if (lines[i].includes('toggleRowSelection')) {
    console.log('L' + (i+1) + ': ' + JSON.stringify(lines[i]));
  }
}

console.log('\n=== Map<string lines ===');
for (let i = 0; i < lines.length; i++) {
  if (lines[i].includes('Map<string')) {
    console.log('L' + (i+1) + ': ' + JSON.stringify(lines[i]));
  }
}