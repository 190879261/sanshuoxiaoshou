const fs = require('fs');
const content = fs.readFileSync('apps/app1/src/components/ChooseProductInfoSingle/index.vue', 'utf8');

const needle = 'toggleRowSelection(row true)';
console.log('1. includes exact string:', content.includes(needle));

const idx = content.indexOf(needle);
console.log('2. indexOf:', idx);

const extracted = content.substring(idx, idx + needle.length);
console.log('3. Extracted:', JSON.stringify(extracted));
console.log('4. Extracted codes:', [...extracted].map(c => c.charCodeAt(0).toString(16)).join(' '));

// Now test regex
const re = /toggleRowSelection\(row\s+true\)/g;
const match = content.match(re);
console.log('5. Regex match:', match);

// What about simple string replace?
const replaced = content.replace(needle, 'toggleRowSelection(row, true)');
console.log('6. Simple replace changed:', replaced !== content);

// Let's also check what char is between "row" and "true" at that position
const rowIdx = content.indexOf('row', idx);
const trueIdx = content.indexOf('true', rowIdx);
const between = content.substring(rowIdx + 3, trueIdx);
console.log('7. Between chars:', JSON.stringify(between));
console.log('8. Between char codes:', [...between].map(c => c.charCodeAt(0).toString(16)).join(' '));