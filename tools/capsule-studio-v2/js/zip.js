// Sıkıştırmasız ZIP: PNG zaten sıkışık, kütüphaneye gerek yok.
const T = Array.from({ length: 256 }, (_, i) => { let c = i; for (let k = 0; k < 8; k++) c = c & 1 ? 0xEDB88320 ^ (c >>> 1) : c >>> 1; return c >>> 0; });
export function crc32(u) { let c = 0xFFFFFFFF; for (const b of u) c = T[(c ^ b) & 255] ^ (c >>> 8); return (c ^ 0xFFFFFFFF) >>> 0; }

/** files: [{name, data: Uint8Array}] → Uint8Array */
export function zip(files, when = new Date()) {
  const enc = new TextEncoder(), parts = [], dir = []; let off = 0;
  const time = (when.getHours() << 11) | (when.getMinutes() << 5) | (when.getSeconds() >> 1), date = ((when.getFullYear() - 1980) << 9) | ((when.getMonth() + 1) << 5) | when.getDate();
  const head = (sig, nm, f, crc, extra) => {
    const b = new DataView(new ArrayBuffer(extra ? 46 : 30)); let p = 0;
    const w2 = (v) => { b.setUint16(p, v, true); p += 2; }, w4 = (v) => { b.setUint32(p, v, true); p += 4; };
    w4(sig); if (extra) w2(20); w2(20); w2(0x800); w2(0); w2(time); w2(date); w4(crc); w4(f.data.length); w4(f.data.length); w2(nm.length); w2(0);
    if (extra) { w2(0); w2(0); w2(0); w4(0); w4(extra.off); }
    return new Uint8Array(b.buffer);
  };
  for (const f of files) {
    const nm = enc.encode(f.name), crc = crc32(f.data);
    const h = head(0x04034b50, nm, f, crc);
    parts.push(h, nm, f.data); dir.push(head(0x02014b50, nm, f, crc, { off }), nm);
    off += h.length + nm.length + f.data.length;
  }
  const size = dir.reduce((s, a) => s + a.length, 0), e = new DataView(new ArrayBuffer(22));
  e.setUint32(0, 0x06054b50, true); e.setUint16(8, files.length, true); e.setUint16(10, files.length, true); e.setUint32(12, size, true); e.setUint32(16, off, true);
  const all = [...parts, ...dir, new Uint8Array(e.buffer)], out = new Uint8Array(all.reduce((s, a) => s + a.length, 0)); let p = 0;
  for (const a of all) { out.set(a, p); p += a.length; }
  return out;
}
