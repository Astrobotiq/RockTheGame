import { test } from 'node:test';
import assert from 'node:assert/strict';
import { drawHero, drawGlove, GLOVE_KINDS, heroAnchors } from '../js/candy-draw.js';
import { defaultPose, POSES } from '../js/rig.js';

test('no NaN in output', () => {
  for (const n of Object.keys(POSES)) {
    const svg = drawHero(defaultPose(n));
    assert.ok(svg.length > 500);
    assert.ok(!svg.includes('NaN') && !svg.includes('undefined'), n);
  }
});

test('glove kinds draw and tag themselves', () => {
  assert.deepEqual(GLOVE_KINDS, ['open', 'fist', 'palm', 'point', 'thumb', 'wall']);
  for (const k of GLOVE_KINDS) assert.ok(drawGlove(k, false).includes(`data-glove="${k}"`));
  const p = defaultPose('dualSwing');
  p.arms.R.glove = 'fist';
  assert.equal(drawHero(p).match(/data-glove="fist"/g).length, 2);
});

test('arm behind body, glove in front by default', () => {
  const svg = drawHero(defaultPose('dualSwing'));
  const body = svg.indexOf('data-part="body"');
  assert.ok(svg.indexOf('data-arm="L"') < body);
  assert.ok(svg.indexOf('data-glove') > body);
});

test('front arm drawn after body', () => {
  const p = defaultPose('dualSwing');
  p.arms.R.front = true;
  const svg = drawHero(p);
  assert.ok(svg.indexOf('data-arm="R"') > svg.indexOf('data-part="body"'));
});

test('no rope, tapered arm layers', () => {
  const svg = drawHero(defaultPose('dualSwing'));
  assert.ok(!svg.includes('data-rope'));
  assert.equal((svg.match(/data-armstroke/g) || []).length, 6);
});

test('hands override for pinned positions', () => {
  const svg = drawHero(defaultPose('dualSwing'), { hands: { L: [-300, -300] } });
  assert.ok(svg.includes('translate(-300 -300)'));
});

test('dress details: hem band and pattern render', () => {
  const p = defaultPose('idle');
  p.dress.hem.on = true; p.dress.pattern = 'stripes';
  const svg = drawHero(p);
  assert.ok(svg.includes('data-part="hem"'));
  assert.ok(svg.includes('data-part="pattern"'));
});

test('anchors cover every editable point', () => {
  const p = defaultPose('idle');
  const a = heroAnchors(p);
  assert.equal(a.dressPts.length, p.dress.pts.length);
  assert.equal(a.crownPts.length, p.crown.pts.length);
  for (const k of ['rotHandle', 'squash', 'crownRot', 'hem', 'look']) assert.ok(Number.isFinite(a[k][0]), k);
});

test('valid xml: no bare attributes', () => {
  const p = defaultPose('dualSwing');
  p.dress.hem.on = true; p.dress.pattern = 'dots'; p.face.mouth = 'grin';
  const tags = drawHero(p).match(/<[a-zA-Z][^>]*>/g);
  for (const t of tags) {
    const rest = t.replace(/^<[a-zA-Z]+/, '').replace(/\/?>$/, '').replace(/\s+[^\s=]+="[^"]*"/g, '').trim();
    assert.equal(rest, '', t.slice(0, 80));
  }
});

test('every mouth and brow draws cleanly and is tagged', async () => {
  const { MOUTHS, BROWS } = await import('../js/candy-draw.js');
  assert.ok(MOUTHS.length >= 9 && BROWS.length >= 5);
  for (const m of MOUTHS) for (const b of BROWS) {
    const p = defaultPose('idle');
    p.face.mouth = m; p.face.brow = b;
    const svg = drawHero(p);
    assert.ok(!svg.includes('NaN') && !svg.includes('undefined'), m + '/' + b);
    if (m !== 'none') assert.ok(svg.includes(`data-mouth="${m}"`), m);
    if (b !== 'none') assert.ok(svg.includes(`data-brow="${b}"`), b);
  }
});

test('lid tilt slants the lids in opposite directions', () => {
  const p = defaultPose('idle');
  p.face.lidTop = 0.3; p.face.lidTilt = 20;
  const svg = drawHero(p);
  assert.ok(svg.includes('rotate(20 ') && svg.includes('rotate(-20 '));
});

test('expressions set the face but keep where it looks', async () => {
  const { EXPRESSIONS, applyExpression } = await import('../js/rig.js');
  assert.ok(Object.keys(EXPRESSIONS).length >= 6);
  const p = defaultPose('idle');
  p.face.look = [0.9, -0.4]; p.face.eyeScale = 1.2;
  applyExpression(p, 'angry');
  assert.equal(p.face.mouth, EXPRESSIONS.angry.mouth);
  assert.equal(p.face.brow, 'angry');
  assert.deepEqual(p.face.look, [0.9, -0.4]);
  assert.equal(p.face.eyeScale, 1.2);
});

test('new gloves have both sides, old set stays available', () => {
  for (const k of GLOVE_KINDS) {
    const b = drawGlove(k, false), m = drawGlove(k, false, 'new', 'palm'), o = drawGlove(k, false, 'old');
    assert.ok(b !== m && b !== o);
    for (const s of [b, m]) { assert.doesNotMatch(s, /NaN|undefined/); assert.equal(s.match(/<path/g).length, 4); }
  }
});
