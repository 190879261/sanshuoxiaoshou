const fs = require('fs');
const { parse, compileScript } = require('@vue/compiler-sfc');

const files = [
  'apps/app1/src/components/ChooseProductInfoSingle/index.vue',
  'apps/app1/src/components/ChooseMaterialInfoSingle/index.vue'
];

for (const f of files) {
  console.log('=== ' + f.split('/').pop() + ' ===');
  const content = fs.readFileSync(f, 'utf8');
  
  console.log('row, true count:', (content.match(/row, true/g) || []).length);
  console.log('row true count:', (content.match(/row true/g) || []).length);
  console.log('Map<string, string>:', content.includes('Map<string, string>()'));
  console.log('Map<string string>:', content.includes('Map<string string>()'));
  console.log('emits(pick, rows):', content.includes("emits('pick', rows)"));
  console.log('emits(pick rows):', content.includes("emits('pick' rows)"));
  
  try {
    const { descriptor } = parse(content, { filename: f });
    compileScript(descriptor, { id: 'test' });
    console.log('VUE COMPILE: OK');
  } catch(e) {
    console.log('VUE COMPILE: ERROR');
    const lines = e.message.split('\n');
    for (let i = 0; i < Math.min(10, lines.length); i++) console.log('  ' + lines[i]);
  }
  console.log('');
}
