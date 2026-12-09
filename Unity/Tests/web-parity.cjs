const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const html = fs.readFileSync(path.join(__dirname, '../../index.html'), 'utf8');
const start = html.indexOf('const SIZE = 4');
const end = html.indexOf('// ---- CPU ----', start);
assert(start >= 0 && end > start, 'Web engine markers not found');

const run = new Function('localStorage', 'store', html.slice(start, end) + `
const rng = mulberry32(91226);
const rules = {same:false, plus:false, combo:false, elemental:false, effects:false};
const decks = [
  [[2,3,2,7], [2,2,2,2], [4,2,2,2], [2,2,2,2], [2,2,2,2], [2,2,2,2], [2,2,2,2], [2,2,2,2], [2,2,2,2], [2,2,2,2]],
  [[2,2,2,2], [5,1,6,2], [2,7,3,4], [4,3,8,1], [1,5,2,6], [7,2,2,5], [3,6,4,2], [2,1,5,7], [4,4,1,3], [6,3,2,2]]
];
const rows = [];
for (let game = 0; game < 12; game++) {
  const first = game % 2 ? 'p' : 'c';
  const makeDeck = sides => sides.map(([n,e,s,w]) => ({n,e,s,w,fx:[]}));
  const p = makeDeck(decks[0]), c = makeDeck(decks[1]);
  const g = {board:newBoard(rules,rng), rules, hands:{p:p.splice(0,3),c:c.splice(0,3)},
    decks:{p,c}, turnsUsed:{p:0,c:0}, moves:[], current:first, turnNo:0};
  rows.push(first);
  while (!isOver(g)) {
    const who = g.current;
    beginTurn(g);
    const cells = emptyCells(g), turn = g.moves.length;
    const cell = game === 0 && turn < 3 ? [0,1,2][turn] : cells[Math.floor(rng()*cells.length)];
    const hand = game === 0 && turn < 3 ? 0 : Math.floor(rng()*g.hands[who].length);
    applyPlace(g,who,hand,cell);
    const owners = g.board.cells.map(card => card ? card.owner : '.').join('');
    const flips = g.moves.at(-1).flips.map(flip => 'ABCD'.indexOf(flip.cell[0]) + 4*(Number(flip.cell[1])-1));
    rows.push([hand,cell,owners,score(g,'p'),score(g,'c'),isOver(g) ? 1 : 0,...flips].join(' '));
  }
}
return rows;
`);
const rows = run({getItem: () => null}, {});
assert.equal(rows[2], '0 1 pp.............. 2 0 0 0');
process.stdout.write(rows.join('\n') + '\n');
