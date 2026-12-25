# acik kenarlara gorunmez duvar; giris/cikis agzi (6 birim ya da ilk katiya kadar) haric
import json,glob,sys
for f in sorted(glob.glob('docs/oda-verisi/[0-9]*.json')):
    d=json.load(open(f,encoding='utf-8'))
    if d.get('id') is None or (len(sys.argv)>1 and str(d['id']) not in sys.argv[1:]):continue
    w,h=d['w'],d['h'];blk=d['solid']+d.get('acid',[]);out=[]
    side=d.get('exitSide','R')
    ops={'L':[],'R':[]};ops[d.get('startSide','L')].append(d['start'][1]);ops[side].append(d['exit'][1])
    for q,y in d.get('gecit',[]):ops[q].append(y)
    for x,oys in((0,ops['L']),(w-1,ops['R'])):
        full=lambda y:any(r[0]<=x+.5<r[0]+r[2] and r[1]<=y+.5<r[1]+r[3] for r in blk)
        op=set()
        for oy in oys:
            y=int(oy)
            while y<h and y<oy+6 and not full(y):op.add(y);y+=1
        y=0
        while y<h:
            if full(y) or y in op:y+=1;continue
            y0=y
            while y<h and not full(y) and y not in op:y+=1
            out.append([0 if x==0 else w-.5,y0,.5,y-y0])
    if any(not any(r[0]<=x+.5<r[0]+r[2] and r[1]+r[3]>=h for r in d['solid']) for x in range(w)):out.append([0,h-.5,w,.5])
    d['rwall']=out;json.dump(d,open(f,'w',encoding='utf-8'),ensure_ascii=False);print(d['id'],out)
