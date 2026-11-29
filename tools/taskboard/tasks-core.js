// TASKS.md üzerinde satır koruyan işlemler: dosya asla baştan üretilmez,
// yalnızca ilgili task satırı değişir veya yer değiştirir.
'use strict';

const SECTIONS = ['Active', 'Waiting On', 'Someday', 'Done'];
const TASK = /^- \[( |x|X)\] (.*)$/;
const MARKER = /\s*\[👤 Kullanıcı[^\]]*\]\s*$/;

class Conflict extends Error {}

function split(text) {
  const eol = text.includes('\r\n') ? '\r\n' : '\n';
  return { lines: text.split(/\r?\n/), eol };
}

function parseLine(raw) {
  const m = raw.match(TASK);
  if (!m) return null;
  let body = m[2];
  const t = { raw, checked: m[1] !== ' ', title: body, category: '', due: '', doneDate: '', desc: '', marker: '' };

  const marker = body.match(MARKER);
  if (marker) {
    t.marker = marker[0].trim().slice(1, -1);
    body = body.slice(0, marker.index);
  }
  const due = body.match(/,?\s*\bdue (\d{4}-\d{2}-\d{2})\s*$/);
  if (due) {
    t.due = due[1];
    body = body.slice(0, due.index);
  }

  const head = body.match(/^(~~)?\*\*(.+?)\*\*((?:\s+#[\w-]+)*)(~~)?(.*)$/);
  if (!head) {
    t.title = body;
    return t;
  }
  t.title = head[2];
  t.category = head[3].trim();
  // Bazı eski satırlarda kategori kalın yazının içinde: **Başlık #test**
  const inner = t.title.match(/^(.*?)\s+(#[\w-]+)$/);
  if (!t.category && inner) {
    t.title = inner[1];
    t.category = inner[2];
  }

  let rest = head[5];
  const done = rest.match(/^\s*\((\d{4}-\d{2}-\d{2})\)/);
  if (done) {
    t.doneDate = done[1];
    rest = rest.slice(done[0].length);
  }
  t.desc = rest.replace(/^\s*-\s+/, '').trim();
  return t;
}

function buildLine(t) {
  let head = `**${t.title}**${t.category ? ' ' + t.category : ''}`;
  if (t.checked) head = `~~${head}~~${t.doneDate ? ` (${t.doneDate})` : ''}`;
  let line = `- [${t.checked ? 'x' : ' '}] ${head}`;
  if (t.desc) line += ` - ${t.desc}`;
  if (t.due) line += `, due ${t.due}`;
  if (t.marker) line += ` [${t.marker}]`;
  return line;
}

function parse(text) {
  const { lines } = split(text);
  const tasks = [];
  const subsections = {};
  let section = '', sub = '';
  for (const line of lines) {
    if (line.startsWith('## ')) {
      section = line.slice(3).trim();
      sub = '';
      subsections[section] = [];
    } else if (line.startsWith('### ')) {
      sub = line.slice(4).trim();
      if (section) subsections[section].push(sub);
    } else if (section) {
      const t = parseLine(line);
      if (t) tasks.push({ ...t, section, sub });
    }
  }
  return { sections: SECTIONS, subsections, tasks };
}

function findLine(lines, raw) {
  const i = lines.indexOf(raw);
  if (i < 0 || !TASK.test(raw)) throw new Conflict('Task dosyada değişmiş; liste yenilendi, tekrar dene.');
  return i;
}

function locate(lines, i) {
  let section = '', sub = '';
  for (let k = 0; k <= i; k++) {
    if (lines[k].startsWith('## ')) { section = lines[k].slice(3).trim(); sub = ''; }
    else if (lines[k].startsWith('### ')) sub = lines[k].slice(4).trim();
  }
  return { section, sub };
}

// Task'ın altındaki girintili satırlar onunla birlikte taşınır / silinir.
function blockLength(lines, i) {
  let n = 1;
  while (i + n < lines.length && /^\s+\S/.test(lines[i + n])) n++;
  return n;
}

function insertBlock(lines, block, section, sub) {
  let start = lines.findIndex(l => l === `## ${section}`);
  if (start < 0) {
    if (lines[lines.length - 1] === '') lines.pop();
    lines.push('', `## ${section}`, '');
    start = lines.length - 2;
  }
  let end = start + 1;
  while (end < lines.length && !lines[end].startsWith('## ')) end++;

  const firstSub = () => {
    let k = start + 1;
    while (k < end && !lines[k].startsWith('### ')) k++;
    return k;
  };

  let from = start, to = firstSub();
  if (sub) {
    from = lines.findIndex((l, k) => k > start && k < end && l === `### ${sub}`);
    if (from < 0) {
      // Done en yeniyi üstte tutar, diğer bölümler sona ekler.
      let at = section === 'Done' ? firstSub() : end;
      while (at > start + 1 && lines[at - 1] === '') at--;
      const added = ['', `### ${sub}`, '', ...block];
      if (at < lines.length && lines[at] !== '') added.push('');
      lines.splice(at, 0, ...added);
      return;
    }
    to = from + 1;
    while (to < end && !lines[to].startsWith('### ')) to++;
  }

  let at = to;
  while (at > from + 1 && lines[at - 1] === '') at--;
  const added = [...block];
  if (at === from + 1) added.unshift(''); // boş başlığın altına
  const next = at === from + 1 && lines[at] === '' ? at + 1 : at;
  if (next < lines.length && lines[next] !== '') added.push('');
  lines.splice(at, next - at, ...added);
}

function removeBlock(lines, i) {
  const block = lines.splice(i, blockLength(lines, i));
  if (lines[i] === '' && lines[i - 1] === '') lines.splice(i, 1);
  return block;
}

// Satırın metnine dokunmadan yalnızca kutu, üstü çizili ve kullanıcı damgasını değiştirir.
function restamp(raw, from, to, today) {
  let [, box, body] = raw.match(TASK);
  body = body.replace(MARKER, '');
  if (to === 'Done') {
    box = 'x';
    if (!body.startsWith('~~')) {
      body = body.replace(/^(\*\*.+?\*\*(?:\s+#[\w-]+)*)/, `~~$1~~ (${today})`);
    }
  } else if (from === 'Done' || box !== ' ') {
    box = ' ';
    body = body.replace(/^~~(.+?)~~(?:\s*\(\d{4}-\d{2}-\d{2}\))?/, '$1');
  }
  return `- [${box}] ${body} [👤 Kullanıcı ${from} → ${to}, ${today}]`;
}

function move(lines, { raw, to }, today) {
  if (!SECTIONS.includes(to)) throw new Error('Bilinmeyen bölüm: ' + to);
  const i = findLine(lines, raw);
  const { section, sub } = locate(lines, i);
  if (section === to) return;
  const block = removeBlock(lines, i);
  block[0] = restamp(block[0], section, to, today);
  insertBlock(lines, block, to, sub);
}

const oneLine = s => String(s || '').replace(/[\r\n]+/g, ' ').trim();

function fields(input) {
  const f = {
    title: oneLine(input.title).replace(/\*\*/g, ''),
    category: oneLine(input.category),
    due: oneLine(input.due),
    desc: oneLine(input.desc),
  };
  if (!f.title) throw new Error('Başlık boş olamaz.');
  if (f.category && !/^#[\w-]+( #[\w-]+)*$/.test(f.category)) throw new Error('Kategori #art gibi olmalı.');
  if (f.due && !/^\d{4}-\d{2}-\d{2}$/.test(f.due)) throw new Error('Tarih YYYY-AA-GG olmalı.');
  return f;
}

function edit(lines, { raw, task }) {
  const i = findLine(lines, raw);
  const old = parseLine(raw);
  const f = fields(task);
  if (Object.keys(f).every(k => f[k] === old[k])) return;
  lines[i] = buildLine({ ...old, ...f });
}

function add(lines, { to, sub, task }, today) {
  if (!SECTIONS.includes(to)) throw new Error('Bilinmeyen bölüm: ' + to);
  const line = buildLine({
    ...fields(task),
    checked: to === 'Done',
    doneDate: to === 'Done' ? today : '',
    marker: `👤 Kullanıcı ekledi → ${to}, ${today}`,
  });
  insertBlock(lines, [line], to, oneLine(sub));
}

function remove(lines, { raw }) {
  removeBlock(lines, findLine(lines, raw));
}

const OPS = { move, edit, add, remove };

function apply(text, op, today) {
  const { lines, eol } = split(text);
  if (!Object.prototype.hasOwnProperty.call(OPS, op.type)) throw new Error('Bilinmeyen işlem: ' + op.type);
  OPS[op.type](lines, op, today);
  return lines.join(eol);
}

module.exports = { apply, parse, parseLine, Conflict, SECTIONS };
