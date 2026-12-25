"""Oda verisinden plan sayfasi uretir: plan_html.py cikti.html "Baslik" "giris metni" 89 90 ...  (metinler JSON'daki "plan" alanindan)"""
import json,glob,sys,html,math
out,title,intro,ids=sys.argv[1],sys.argv[2],sys.argv[3],sys.argv[4:]
R=[json.load(open(glob.glob(f'docs/oda-verisi/{i}-*.json')[0],encoding='utf-8')) for i in ids]
C=dict(solid='#aa6e4a',acid='#22b822',spike='#4a4654',node='#ff5a1f',spiral='#2343c8',key='#ffb000',door='#5a2d0c',star='#e6007a',one='#7d5fc4',pad='#e6007a',cp='#00a0dc',haz='#22b822')
def svg(d,s=11,rota=True):
    W,H=d['w'],d['h'];o=[f'<svg viewBox="0 0 {W*s} {H*s}" role="img" aria-label="{html.escape(d["name"])} haritası">'];X=lambda x:round(x*s,1);Y=lambda y:round((H-y)*s,1)
    rc=lambda r,c,e='':o.append(f'<rect x="{X(r[0])}" y="{Y(r[1]+r[3])}" width="{X(r[2])}" height="{X(r[3])}" fill="{c}" {e}/>')
    for z in d.get('zones',[]):rc(z,'#e2453c' if z[4]<0 else '#2343c8','fill-opacity=".28"')
    for r in d.get('acid',[]):rc(r,C['acid'])
    for r in d['solid']:rc(r,C['solid'],'stroke="#aa6e4a" stroke-width="1"')
    for q in d.get('spikes',[]):
        n=max(1,round(q['len']));t=.6
        for i in range(n):
            a=i*q['len']/n;b=(i+1)*q['len']/n;m=(a+b)/2;x,y,f=q['x'],q['y'],q['f']
            P=[(x,y+a),(x,y+b),(x+(t if f=='R' else -t),y+m)] if f in 'LR' else [(x+a,y),(x+b,y),(x+m,y+(t if f=='U' else -t))]
            o.append('<polygon points="'+' '.join(f'{X(u)},{Y(v)}' for u,v in P)+f'" fill="{C["spike"]}"/>')
    for r in d.get('oneway',[]):rc([r[0],r[1]-.4,r[2],.4],C['one'])
    for b in d.get('brk',[]):
        for j in range(b['n']):rc([b['x']+j+.06,b['y']-1,.88,1],'#e0a070','stroke="#15121a" stroke-width="1.5"')
    for r in d.get('swap',[]):rc(r['a'],'#ff5ab2');rc(r['b'],'none','stroke="#4d8cff" stroke-width="3" stroke-dasharray="6 4"')
    for r in d.get('pads',[]):rc([r[0],r[1],r[2],.5],C['pad'])
    for a,b,k,l in d.get('tpads',[]):o.append(f'<polygon points="{X(a)},{Y(b)} {X(a+k*l)},{Y(b)} {X(a)},{Y(b+l)}" fill="{C["pad"]}"/>')
    for a,b,r in d.get('cpads',[]):o.append(f'<circle cx="{X(a)}" cy="{Y(b)}" r="{X(r)}" fill="{C["pad"]}"/>')
    for t in d.get('tdoors',[]):rc(t[:4],'#2343c8' if t[4] else '#e2453c')
    def yolu(m):
        if m.get('b') and m['b']!=m['a']:o.append(f'<line x1="{X(m["a"][0])}" y1="{Y(m["a"][1])}" x2="{X(m["b"][0])}" y2="{Y(m["b"][1])}" stroke="#15121a" stroke-width="2" stroke-dasharray="5 5"/>')
    for q in d.get('wrap',[]):
        (ax,ay),(bx,by)=q['a'],q['b'];o.append(f'<line x1="{X(ax)}" y1="{Y(ay)}" x2="{X(bx)}" y2="{Y(by)}" stroke="{C["pad"] if q.get("pad") else "#15121a"}" stroke-width="2" stroke-dasharray="3 5"/>')
        for i in range(q['n']):
            u=i/q['n'];rc([ax+(bx-ax)*u-q['w']/2,ay+(by-ay)*u-q['h']/2,q['w'],q['h']],C['pad'] if q.get('pad') else C['one'],'stroke="#15121a" stroke-width="1.5"')
        u=.93;L=((bx-ax)**2+(by-ay)**2)**.5;tx,ty=(bx-ax)/L,(by-ay)/L;px,py=bx,by
        o.append(f'<path d="M{X(px)} {Y(py)} L{X(px-tx-ty*.6)} {Y(py-ty+tx*.6)} L{X(px-tx+ty*.6)} {Y(py-ty-tx*.6)} Z" fill="#15121a"/>')
    for m in d.get('mov',[])+d.get('trig',[]):yolu(m);rc([m['a'][0]-m['w']/2,m['a'][1]-m['h']/2,m['w'],m['h']],C['one'],'stroke="#15121a" stroke-width="1.5"')
    for m in d.get('haz',[]):
        if m['k']=='orb':
            c,a=m['c'],math.radians(m['ang']);o.append(f'<circle cx="{X(c[0])}" cy="{Y(c[1])}" r="{X(m["R"])}" fill="none" stroke="#15121a" stroke-dasharray="4 5"/><circle cx="{X(c[0]+m["R"]*math.cos(a))}" cy="{Y(c[1]+m["R"]*math.sin(a))}" r="{X(m["r"])}" fill="{C["haz"]}" stroke="#15121a"/>')
        else:yolu(m);rc([m['a'][0]-m['w']/2,m['a'][1]-m['h']/2,m['w'],m['h']],C['haz'],'stroke="#15121a" stroke-width="1.5"')
    for n in d.get('nodes',[]):
        if isinstance(n,dict) and 'trig' in n:t=d['trig'][n['trig']];p,n=[t['a'][0]+n['off'][0],t['a'][1]+n['off'][1]],n
        else:p=n if isinstance(n,list) else n.get('p') or n['a']
        sp=isinstance(n,dict) and n.get('spin');c=C['spiral'] if sp else C['node']
        if isinstance(n,dict) and n.get('b'):yolu(n)
        o.append(f'<circle cx="{X(p[0])}" cy="{Y(p[1])}" r="{X(.9)}" fill="{c}" stroke="#15121a" stroke-width="2"/>')
        if sp or (isinstance(n,dict) and n.get('turn')):
            o.append(f'<text x="{X(p[0])}" y="{Y(p[1]+1.3)}" text-anchor="middle" font-size="24" font-weight="800">{("⇄" if n.get("rev") else "↺" if sp>0 else "↻") if sp else "⟳"}</text>')
    if 'door' in d:rc(d['door'],C['door'])
    for a,b in d.get('keys',[]):o.append(f'<polygon points="{X(a-.8)},{Y(b+.6)} {X(a+.8)},{Y(b+.6)} {X(a)},{Y(b-.9)}" fill="{C["key"]}" stroke="#15121a" stroke-width="1.5"/>')
    for a,b in d.get('jars',[]):o.append(f'<circle cx="{X(a)}" cy="{Y(b)}" r="{X(.8)}" fill="#c026d3" stroke="#15121a"/>')
    if 'star' in d:o.append(f'<text x="{X(d["star"][0])}" y="{Y(d["star"][1]-.8)}" text-anchor="middle" font-size="28" fill="{C["star"]}" stroke="#15121a" stroke-width=".8">★</text>')
    for a,b in [d['start']]+d.get('cps',[]):o.append(f'<circle cx="{X(a)}" cy="{Y(b+.7)}" r="{X(.55)}" fill="{C["cp"]}" stroke="#15121a"/>')
    y=d.get('yol') or d.get('yolY')
    if rota and y:
        P=[[d['start'][0],d['start'][1]+.7]]+y;o.append('<polyline points="'+' '.join(f'{X(a)},{Y(b)}' for a,b in P)+'" fill="none" stroke="#15121a" stroke-width="2.5" stroke-dasharray="3 6" stroke-linecap="round" opacity=".75"/>')
        for i,(a,b) in enumerate(y,1):o.append(f'<circle cx="{X(a)}" cy="{Y(b)}" r="8" fill="#fff" stroke="#15121a"/><text x="{X(a)}" y="{Y(b)+4}" text-anchor="middle" font-size="10">{i}</text>')
    o.append('</svg>');return ''.join(o)
def yerlestir():
    pos={};byid={d['id']:d for d in R}
    for d in R:
        q=byid.get(d.get('planPrev',d.get('prev')))
        if not q:pos[d['id']]=(0,0);continue
        px,py=pos[q['id']];side,y=d.get('bagla') or [q.get('exitSide','R'),q['exit'][1]]
        pos[d['id']]=(px+q['w'] if side=='R' else px-d['w'],py+y-d['start'][1])
    return pos
pos=yerlestir();x0=min(p[0] for p in pos.values());y0=min(p[1] for p in pos.values());W=max(pos[d['id']][0]+d['w'] for d in R)-x0;H=max(pos[d['id']][1]+d['h'] for d in R)-y0
for i,a in enumerate(R):
    for b in R[i+1:]:
        p,q=pos[a['id']],pos[b['id']];ox=min(p[0]+a['w'],q[0]+b['w'])-max(p[0],q[0]);oy=min(p[1]+a['h'],q[1]+b['h'])-max(p[1],q[1])
        if ox>0 and oy>0:print('CAKISMA',a['name'],b['name'],ox,oy)
big=[f'<svg viewBox="0 0 {W*5} {H*5}">']
for d in R:
    p=pos[d['id']];x,y=(p[0]-x0)*5,(H-(p[1]-y0)-d['h'])*5
    big.append(f'<rect x="{x}" y="{y}" width="{d["w"]*5}" height="{d["h"]*5}" fill="#aad8ee" stroke="#15121a" stroke-width="2"/>'+svg(d,5,False).replace('<svg ',f'<svg x="{x}" y="{y}" width="{d["w"]*5}" height="{d["h"]*5}" ',1)+f'<text x="{x+8}" y="{y+24}" font-size="20" font-weight="800" paint-order="stroke" stroke="#fff" stroke-width="4">{d["id"]} {html.escape(d["name"])}</text>')
big.append('</svg>')
css="body{margin:0;background:#f4efe2;color:#15121a;font:16px/1.55 system-ui,sans-serif}main{max-width:1100px;margin:auto;padding:28px 18px}h1{font-size:40px;margin:0 0 8px}h2{margin:44px 0 6px}svg{max-width:100%;height:auto;display:block}.m{background:#aad8ee;border:3px solid #15121a;overflow:auto}dl{display:grid;grid-template-columns:150px 1fr;gap:6px 14px}dt{font-weight:700}dd{margin:0}.k span{display:inline-block;margin:0 14px 6px 0}.k i{display:inline-block;width:13px;height:13px;margin-right:5px;border:1px solid #15121a;vertical-align:-2px}@media(max-width:640px){dl{grid-template-columns:1fr}}"
key=[('kanca','node'),('spiral','spiral'),('asit','acid'),('diken','spike'),('anahtar','key'),('kapı','door'),('ped','pad'),('platform','one'),('checkpoint','cp')]
b=[f'<!DOCTYPE html><html lang="tr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{html.escape(title)}</title><style>{css}</style></head><body><main><h1>{html.escape(title)}</h1><p>{intro}</p><p>Oyunda denenmedi. Yollar basitleştirilmiş bir hareket simülasyonuyla arandı; oyuncu hatasını ve hissi bilmez.</p><p class="k">'+''.join(f'<span><i style="background:{C[c]}"></i>{t}</span>' for t,c in key)+'<span>★ yıldız</span></p><h2>Dizilim</h2><div class="m">'+''.join(big)+'</div>']
for d in R:
    b.append(f'<h2>{d["id"]}. {html.escape(d["name"])}</h2><p>{d["w"]} × {d["h"]}'+(f' · güneş {d["sun"]} sn' if d.get('sun') else '')+f'</p><div class="m">{svg(d)}</div><dl>'+''.join(f'<dt>{k}</dt><dd>{v}</dd>' for k,v in d.get('plan',{}).items())+'</dl>')
b.append('</main></body></html>');open(out,'w',encoding='utf-8').write(''.join(b));print('yazildi',out,'dunya',W,'x',H)
