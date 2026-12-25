import { test } from 'node:test';
import assert from 'node:assert/strict';
import { createScene, addLayer, getLayer, toJSON, fromJSON } from '../js/scene.js';
import { sceneInner } from '../js/render.js';
import { poseForSpeed } from '../js/fx.js';

test('speed effects sit behind the title and never enter the logo file', () => {
  const s = createScene('header'); addLayer(s, { kind: 'text', text: 'ROCK' });
  const l = getLayer(s, addLayer(s, { kind: 'hero' }));
  assert.doesNotMatch(sceneInner(s), /data-fx/);
  for (const kind of ['dash', 'sling']) {
    l.pose.fx.kind = kind; const svg = sceneInner(s);
    assert.ok(svg.indexOf('data-fx="' + kind) > 0 && svg.indexOf('data-fx') < svg.indexOf('data-id'));
    assert.doesNotMatch(svg, /NaN|undefined/);
  }
  s.size = 'logo'; assert.doesNotMatch(sceneInner(s), /data-fx/);
});

test('old heroes load without an effect, speed pose is valid', () => {
  const s = createScene('header'), id = addLayer(s, { kind: 'hero' });
  delete getLayer(s, id).pose.fx; assert.doesNotMatch(sceneInner(s), /data-fx|undefined/);
  const p = getLayer(fromJSON(toJSON(s)), id).pose; assert.equal(p.fx.kind, 'none');
  for (const d of [-180, -35, 0, 90, 180]) { p.fx.dir = d; poseForSpeed(p); assert.ok(p.rot >= -180 && p.rot <= 180); }
});

test('surroundings blur follows the hero, flips with it and stays out of the logo', () => {
  const s = createScene('header'), l = getLayer(s, addLayer(s, { kind: 'hero' }));
  const pan = () => sceneInner(s).match(/data-pan="1" transform="rotate\(([-\d.]+)/)?.[1];
  assert.equal(pan(), undefined);
  for (const kind of ['sling', 'flow']) {
    l.pose.fx.kind = kind; l.pose.fx.dir = -30; l.flip = false; assert.equal(pan(), '-30');
    l.flip = true; assert.equal(pan(), '210');
    assert.doesNotMatch(sceneInner(s), /NaN|undefined/);
  }
  l.pose.fx.blur = 0; assert.equal(pan(), undefined);
  l.pose.fx.blur = 1; l.pose.fx.kind = 'dash'; assert.equal(pan(), undefined);
  l.pose.fx.kind = 'flow'; s.size = 'logo'; assert.equal(pan(), undefined);
});
