// node uret.js <sahne> <cikti.mov|cikti.png> [kareler]
// Sahneyi arka planda Edge ile çizer, kareleri ffmpeg'e verir. .mov saydamdır (ProRes 4444); kare listesi verilirse yan yana tek PNG.
const http = require('http'), fs = require('fs'), path = require('path'), os = require('os'), { spawn } = require('child_process');
const [scene, out, frames] = process.argv.slice(2), root = path.join(__dirname, '..'), EDGE = process.env.EDGE || 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const MIME = { '.html': 'text/html', '.js': 'text/javascript', '.ttf': 'font/ttf' }, n = frames ? frames.split(',').length : 0;
const enc = n ? ['-vf', `scale=360:-1,tile=${Math.min(n, 6)}x${Math.ceil(n / 6)}:color=0x555555`, '-frames:v', '1'] : ['-c:v', 'prores_ks', '-profile:v', '4444', '-pix_fmt', 'yuva444p10le', '-alpha_bits', '16', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-colorspace', 'bt709'];
const vf = n ? enc : ['-vf', 'scale=out_color_matrix=bt709:out_range=tv', ...enc];
const ff = spawn('ffmpeg', ['-v', 'error', '-f', 'image2pipe', '-framerate', '60', '-c:v', 'png', '-i', '-', ...vf, '-y', out], { stdio: ['pipe', 'inherit', 'inherit'] });
const prof = fs.mkdtempSync(path.join(os.tmpdir(), 'motif-')); let edge, count = 0;
const end = (code) => { edge?.kill(); srv.close(); srv.closeAllConnections(); setTimeout(() => { try { fs.rmSync(prof, { recursive: true, force: true }); } catch {} process.exit(code); }, 800); };
const srv = http.createServer((q, s) => {
  if (q.method === 'POST') {
    const c = []; q.on('data', (d) => c.push(d)).on('end', () => {
      const b = Buffer.concat(c);
      if (q.url === '/hata') { console.error(b.toString()); s.end(); return end(1); }
      if (q.url === '/kare') { count++; return ff.stdin.write(b, () => s.end()); }
      s.end(); ff.on('close', (k) => { console.log(count + ' kare → ' + out); end(k); }); ff.stdin.end();
    }); return;
  }
  const f = path.join(root, decodeURIComponent(q.url.split('?')[0]));
  if (!f.startsWith(root) || !fs.existsSync(f) || fs.statSync(f).isDirectory()) { s.statusCode = 404; return s.end(); }
  s.setHeader('Content-Type', MIME[path.extname(f)] || 'application/octet-stream'); fs.createReadStream(f).pipe(s);
}).listen(0, '127.0.0.1', () => {
  edge = spawn(EDGE, ['--headless=new', '--disable-gpu', '--no-first-run', '--user-data-dir=' + prof, `http://127.0.0.1:${srv.address().port}/video-motifleri/index.html?sahne=${scene}&uret=1${n ? '&kareler=' + frames : ''}`], { stdio: 'ignore' });
});
