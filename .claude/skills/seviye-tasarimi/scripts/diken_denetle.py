"""Dikenin arkasinda kati var mi? diken_denetle.py NN ...  (hepsi: arguman yok)"""
import json,glob,sys
for f in sorted(glob.glob('docs/oda-verisi/[0-9]*.json')):
    d=json.load(open(f,encoding='utf-8'))
    if len(sys.argv)>1 and str(d.get('id')) not in sys.argv[1:]:continue
    S=list(d['solid'])+[[m['a'][0]-m['w']/2,m['a'][1]-m['h']/2,m['w'],m['h']] for m in d.get('mov',[])+d.get('trig',[])]
    S+=[[o[0],o[1]-.5,o[2],.5] for o in d.get('oneway',[])]
    S+=[[b['x'],b['y']-1,b['n'],1] for b in d.get('brk',[])]
    inn=lambda x,y:any(r[0]<=x<=r[0]+r[2] and r[1]<=y<=r[1]+r[3] for r in S)
    for q in d.get('spikes',[]):
        x,y,n=q['x'],q['y'],q['len'];k=max(1,int(n));dx,dy={'R':(-.1,0),'L':(.1,0),'U':(0,-.1),'D':(0,.1)}[q['f']]
        t=[(x+dx,y+(i+.5)*n/k) if q['f'] in'LR' else (x+(i+.5)*n/k,y+dy) for i in range(k)]
        bos=sum(not inn(*p) for p in t);gom=sum(inn(p[0]-2*dx,p[1]-2*dy) for p in t)
        if bos or gom:print(d.get('id'),d['name'],q,'arkasi bos',bos,'gomulu',gom,'/',k)
