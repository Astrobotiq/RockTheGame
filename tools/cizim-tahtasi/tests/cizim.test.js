// node --test tools/cizim-tahtasi/tests/cizim.test.js
const test = require('node:test'), assert = require('node:assert'), fs = require('fs'), os = require('os'), path = require('path');
const { spawn } = require('child_process');
const { dikdortgen, ozet } = require('../oku');

test('kareler dikdörtgene toplanır, alan korunur', () => {
  assert.deepStrictEqual(dikdortgen(['0,0', '1,0', '0,1', '1,1', '5,3']), [[0, 0, 2, 2], [5, 3, 1, 1]]);
});
test('işaret, değdiği parçayı söyler; silinen kare sayılmaz', () => {
  const s = ozet({ ad: 'a', tur: 'duzelt', w: 20, h: 20, kaynak: 'k', oda: { nodes: [[10, 10], [2, 2]] }, ogeler: [
    { t: 'cizgi', k: 'begenmedim', g: 1, p: [[9, 9, 1], [11, 11, 1]] }, { t: 'cizgi', k: 'begenmedim', g: 1, p: [[11, 9, 1], [9, 11, 1]] },
    { t: 'hucre', k: 'zemin', c: ['0,0', '1,0'] }, { t: 'hucre', k: 'sil', c: ['1,0'] }] });
  assert.match(s, /2 çizgi.*nodes\[0\]$/m); assert.doesNotMatch(s, /nodes\[1\]/); assert.match(s, /zemin \(kesin\): \[\[0,0,1,1\]\]/);
});
test('sunucu anahtarsız vermez, çizimi klasöre yazar', async t => {
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'cizim-')), port = 5391;
  const p = spawn(process.execPath, [path.join(__dirname, '../server.js'), '--port', port, '--cikti', d]);
  t.after(() => { p.kill(); fs.rmSync(d, { recursive: true, force: true }); });
  await new Promise(r => p.stdout.once('data', r));
  const u = `http://127.0.0.1:${port}`, k = fs.readFileSync(path.join(__dirname, '../.anahtar'), 'utf8'), H = { 'X-Anahtar': k };
  assert.equal((await fetch(u + '/api/odalar')).status, 403);
  assert.ok((await (await fetch(u + '/api/odalar', { headers: H })).json()).veri.length > 0);
  assert.equal((await fetch(u + '/api/resim/..%2Fserver.js', { headers: H })).status, 404);
  assert.equal((await fetch(u + '/.anahtar')).status, 404);
  const g = { ad: '../../Kötü Ad', tur: 'yeni', w: 1, h: 1, ogeler: [], resim: 'data:image/png;base64,iVBORw0KGgo=' };
  const r = await (await fetch(u + '/api/cizim', { method: 'POST', headers: H, body: JSON.stringify(g) })).json();
  assert.match(r.klasor, /^[\d-]+-kotu-ad$/); assert.ok(fs.existsSync(path.join(d, r.klasor, 'resim.png')));
  assert.equal((await fetch(u + '/api/cizim', { method: 'POST', headers: H, body: '{}' })).status, 400);
});
test('sonradan yazılan oda listeye düşer, yarım dosya listeyi bozmaz', async t => {
  const d = fs.mkdtempSync(path.join(os.tmpdir(), 'odalar-')), port = 5392;
  const p = spawn(process.execPath, [path.join(__dirname, '../server.js'), '--port', port, '--cikti', path.join(d, 'c'), '--odalar', d]);
  t.after(() => { p.kill(); fs.rmSync(d, { recursive: true, force: true }); });
  await new Promise(r => p.stdout.once('data', r));
  const H = { 'X-Anahtar': fs.readFileSync(path.join(__dirname, '../.anahtar'), 'utf8') }, al = async y => (await fetch(`http://127.0.0.1:${port}/api/${y}`, { headers: H })).json();
  const once = (await al('surum')).surum;
  fs.writeFileSync(path.join(d, '101-yeni.json'), '{"name":"Yeni","w":10,"h":10,"durum":"taslak"}');
  fs.writeFileSync(path.join(d, '102-yarim.json'), '{"name":"Yar');
  assert.notEqual((await al('surum')).surum, once);
  assert.deepStrictEqual((await al('odalar')).veri.map(o => [o.id, o.oda.durum, o.anahtar]), [[101, 'taslak', 'oda-101']]);
  fs.writeFileSync(path.join(d, '101-ikiz.json'), '{"name":"İkiz","w":10,"h":10}');
  assert.equal(new Set((await al('odalar')).veri.map(o => o.anahtar)).size, 2);
});
