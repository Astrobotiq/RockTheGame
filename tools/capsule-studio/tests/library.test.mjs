import { test } from 'node:test';
import assert from 'node:assert/strict';
import { LIBRARY, drawItem, HOOK_RINGS } from '../js/library.js';

test('every library item draws', () => {
  assert.ok(LIBRARY.length >= 18);
  for (const it of LIBRARY) {
    const l = { id: 'x', kind: it.kind, type: it.type, ...it.defaults };
    const svg = drawItem(l, 400);
    assert.ok(svg.length > 20, it.type);
    assert.ok(!svg.includes('NaN') && !svg.includes('undefined'), it.type);
  }
});

test('hook node ring order', () => {
  assert.deepEqual(HOOK_RINGS, ['#ffd23a', '#f4462a', '#ff8a2a', '#9fb83a', '#2bb5a6', '#fff8e6']);
  const svg = drawItem({ id: 'n', kind: 'node', type: 'hookNode', w: 0.2, h: 0.2 }, 400);
  let last = -1;
  for (const c of HOOK_RINGS.slice().reverse()) {
    const i = svg.indexOf(c);
    assert.ok(i > last, c);
    last = i;
  }
});

test('doodles use wobble filter', () => {
  const svg = drawItem({ id: 'd', kind: 'doodle', type: 'dCircle', w: 0.2, h: 0.2, stroke: '#FCAE04' }, 400);
  assert.ok(svg.includes('url(#wob)'));
});
