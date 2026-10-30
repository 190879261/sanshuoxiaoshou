const fs = require('fs');
const files = [
  'apps/app1/src/components/ChooseProductInfoSingle/index.vue',
  'apps/app1/src/components/ChooseMaterialInfoSingle/index.vue'
];

const replacements = [
  ['toggleRowSelection(row true)', 'toggleRowSelection(row, true)'],
  ['Map<string string>()', 'Map<string, string>()'],
  ["set('FlagText' 'Flag')", "set('FlagText', 'Flag')"],
  ["emits('pick' rows)", "emits('pick', rows)"],
  ['sortChange(sc orderByColumnMap)', 'sortChange(sc, orderByColumnMap)'],
  ["api.get('api/ProductCategory/get/tree' {", "api.get('api/ProductCategory/get/tree', {"],
  ["api.get('api/MaterialCategory/get/tree' {", "api.get('api/MaterialCategory/get/tree', {"],
  ["api.post('api/ProductInfo/get/pagelist' fianlSearchQuery)", "api.post('api/ProductInfo/get/pagelist', fianlSearchQuery)"],
  ["api.post('api/MaterialInfo/get/pagelist' fianlSearchQuery)", "api.post('api/MaterialInfo/get/pagelist', fianlSearchQuery)"],
  ['const { pageInfo dataTotal sizeChange currentChange sortChange }', 'const { pageInfo, dataTotal, sizeChange, currentChange, sortChange }'],
  ['(_row _column cellValue _index)', '(_row, _column, cellValue, _index)']
];

for (const f of files) {
  let c = fs.readFileSync(f, 'utf8');
  let total = 0;
  for (const [from, to] of replacements) {
    if (c.includes(from)) {
      const count = (c.split(from).length - 1);
      c = c.split(from).join(to);
      total += count;
      console.log('  Replaced ' + count + 'x: ' + from.substring(0, 50));
    }
  }
  
  // Fix withDefaults comma
  const lines = c.split(/\r?\n/);
  let fixedLines = [];
  for (let i = 0; i < lines.length; i++) {
    fixedLines.push(lines[i]);
    if (lines[i].trim() === '}>()' && i + 1 < lines.length && lines[i+1].trim().startsWith('{')) {
      fixedLines[fixedLines.length - 1] = lines[i].replace('}>()', '}>(),');
      console.log('  Fixed withDefaults at L' + (i+1));
    }
  }
  c = fixedLines.join('\n');
  
  fs.writeFileSync(f, c, 'utf8');
  console.log('DONE: ' + f + ' (' + total + ' replacements)');
  console.log('');
}