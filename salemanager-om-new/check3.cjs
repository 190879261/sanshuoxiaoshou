const fs = require('fs');
const { parse, compileScript } = require('@vue/compiler-sfc');

const files = [
  'apps/app1/src/components/ChooseProductInfoSingle/index.vue',
  'apps/app1/src/components/ChooseMaterialInfoSingle/index.vue'
];

for (const f of files) {
  console.log('========== ' + f.split('/').pop() + ' ==========');
  const content = fs.readFileSync(f, 'utf8');
  
  // Raw byte check on the first toggleRowSelection occurrence
  const idx = content.indexOf('toggleRowSelection');
  const parenIdx = content.indexOf('(', idx);
  const byte13 = content.charCodeAt(parenIdx + 4); // after "row"
  const byte14 = content.charCodeAt(parenIdx + 5); // after that
  console.log('After "row": charCode[' + (parenIdx+4) + '] = 0x' + byte13.toString(16) + ', charCode[' + (parenIdx+5) + '] = 0x' + byte14.toString(16));
  
  // Count all occurrences
  let noComma = 0, withComma = 0;
  let searchFrom = 0;
  while ((searchFrom = content.indexOf('toggleRowSelection', searchFrom)) !== -1) {
    const p = content.indexOf('(', searchFrom);
    const between = content.substring(p + 4, p + 8);
    if (between.startsWith(', ')) withComma++;
    else noComma++;
    searchFrom++;
  }
  console.log('toggleRowSelection WITH comma:', withComma, '| WITHOUT comma:', noComma);
  
  try {
    const { descriptor } = parse(content, { filename: f });
    compileScript(descriptor, { id: 'test' });
    console.log('VUE COMPILE: OK');
  } catch(e) {
    console.log('VUE COMPILE: ERROR');
    const lines = e.message.split('\n');
    for (let i = 0; i < Math.min(8, lines.length); i++) console.log('  ' + lines[i]);
  }
  console.log('');
}