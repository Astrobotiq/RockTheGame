// Görev panosu: node tools/taskboard/server.js [--open] [--port 5317] [--file yol/TASKS.md]
'use strict';

const http = require('http');
const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const { exec } = require('child_process');
const core = require('./tasks-core');

const arg = name => {
  const i = process.argv.indexOf('--' + name);
  return i < 0 ? null : process.argv[i + 1];
};
const port = Number(arg('port') || 5317);
const file = path.resolve(arg('file') || path.join(__dirname, '..', '..', 'TASKS.md'));
const url = `http://localhost:${port}/`;
const openBrowser = () => process.argv.includes('--open') && exec(`start "" "${url}"`);

function today() {
  const d = new Date();
  const p = n => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}`;
}

function state() {
  const text = fs.readFileSync(file, 'utf8');
  const version = crypto.createHash('sha1').update(text).digest('hex');
  return { ...core.parse(text), version, today: today(), file };
}

function send(res, status, body, type = 'application/json') {
  res.writeHead(status, { 'Content-Type': type + '; charset=utf-8', 'Cache-Control': 'no-store' });
  res.end(typeof body === 'string' ? body : JSON.stringify(body));
}

const server = http.createServer((req, res) => {
  // Başka bir sitenin tarayıcı üzerinden dosyaya yazmasını engelle.
  const host = req.headers.host;
  if (host !== `localhost:${port}` && host !== `127.0.0.1:${port}`) return send(res, 403, { error: 'host' });

  try {
    if (req.method === 'GET' && req.url === '/') {
      return send(res, 200, fs.readFileSync(path.join(__dirname, 'index.html'), 'utf8'), 'text/html');
    }
    if (req.method === 'GET' && req.url === '/api/tasks') return send(res, 200, state());
    if (req.method === 'POST' && req.url === '/api/op') {
      const origin = req.headers.origin;
      if ((origin && origin !== `http://${host}`) || !/^application\/json/.test(req.headers['content-type'] || '')) {
        return send(res, 403, { error: 'origin' });
      }
      const chunks = [];
      req.on('data', c => chunks.push(c));
      req.on('end', () => {
        try {
          const op = JSON.parse(Buffer.concat(chunks).toString('utf8'));
          // Oku ve yaz aynı senkron adımda: arada başka istek giremez.
          const text = fs.readFileSync(file, 'utf8');
          const next = core.apply(text, op, today());
          if (next !== text) fs.writeFileSync(file, next, 'utf8');
          send(res, 200, state());
        } catch (e) {
          send(res, e instanceof core.Conflict ? 409 : 400, { error: e.message });
        }
      });
      return;
    }
    send(res, 404, { error: 'yok' });
  } catch (e) {
    send(res, 500, { error: e.message });
  }
});

server.on('error', e => {
  if (e.code === 'EADDRINUSE') {
    console.log(`Pano zaten açık: ${url}`);
    openBrowser();
    return;
  }
  throw e;
});

server.listen(port, '127.0.0.1', () => {
  console.log(`Görev panosu: ${url}\nDosya: ${file}\nKapatmak için bu pencereyi kapat.`);
  openBrowser();
});
