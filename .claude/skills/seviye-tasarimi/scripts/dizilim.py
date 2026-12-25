"""Odalarin test sahnesindeki yerleri -> docs/oda-verisi/dizilim.json. Cikis y = sonraki giris y, 1 birim dikis. Cakisan zincir yeni seride gecer."""
import json,glob
D={}
for f in glob.glob('docs/oda-verisi/[0-9]*.json'):
    d=json.load(open(f,encoding='utf-8'));d['id']=int(f.replace(chr(92),'/').split('/')[-1].split('-')[0]);D[d['id']]=d
ilk=[46,47,45]+[i for i in range(48,97) if i in D];grup=[ilk[:ilk.index(89)] if 89 in ilk else ilk]
BAS=set() # yeni dizilerin ilk odalari
rest=sorted(i for i in D if i>=89);cur=[]
for i in rest:
    if i not in BAS and cur and D[i].get('prev') is not None and (D[i]['prev'] in cur or D[i]['prev']==0):cur.append(i)
    else:
        if cur:grup.append(cur)
        cur=[i]
if cur:grup.append(cur)
seritler=[]
def carp(P,i,x,y,izin):
    d=D[i]
    for j,(a,b) in P.items():
        if j in izin:continue
        e=D[j];ox=min(x+d['w'],a+e['w'])-max(x,a);oy=min(y+d['h'],b+e['h'])-max(y,b)
        if ox>1 and oy>0:return j
for g in grup:
    P={}
    for k,i in enumerate(g):
        d=D[i]
        if not P:P[i]=(0,0);continue
        q=d.get('planPrev',d.get('prev'));q=q if q in P else g[k-1]
        a=D[q];side,y=d.get('bagla') or [a.get('exitSide','R'),a['exit'][1]]
        px,py=P[q];x=px+a['w']-1 if side=='R' else px-d['w']+1;yy=py+y-d['start'][1]
        kom={q}|({113} if d.get('prev')==0 else set())|({116} if d.get('bagla') and d['prev']==113 else set())
        bek='R' if side=='L' else 'L'
        if d.get('startSide','L')!=bek:c='GIRIS KENARI UYMUYOR'
        else:c=carp(P,i,x,yy,kom)
        if c:print('yeni serit',i,d['name'],'neden',c);seritler.append(P);P={i:(0,0)}
        else:P[i]=(x,yy)
    seritler.append(P)
out=[];top=0
for n,P in enumerate(seritler):
    x0=min(p[0] for p in P.values());y0=min(p[1] for p in P.values());h=max(P[i][1]+D[i]['h'] for i in P)-y0
    for i,(x,y) in P.items():
        X,Y=x-x0,y-y0+top;out.append(dict(id=i,serit=n+1,ad=D[i]['name'],merkez=[X+D[i]['w']/2,Y+D[i]['h']/2]))
    print('serit',n+1,list(P),'en',max(P[i][0]+D[i]['w'] for i in P)-x0,'boy',h);top+=h+40
json.dump(out,open('docs/oda-verisi/dizilim.json','w',encoding='utf-8'),ensure_ascii=False,indent=0)
