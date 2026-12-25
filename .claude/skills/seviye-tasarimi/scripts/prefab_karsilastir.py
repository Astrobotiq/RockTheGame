"""Kurulan oda prefab'ini docs/oda-verisi ile karsilastirir (yalniz dosya okur). Kullanim: prefab_karsilastir.py 48 49 ..."""
import re,json,glob,sys,collections
names={}
for m in glob.glob('Assets/Prefab/**/*.prefab.meta',recursive=True):
    g=re.search(r'guid: (\w+)',open(m,encoding='utf-8').read());names[g[1]]=m.replace('\\','/').split('/')[-1][:-12]
for id in sys.argv[1:]:
    d=json.load(open(glob.glob(f'docs/oda-verisi/{id}-*.json')[0],encoding='utf-8'))
    ps=glob.glob(f'Assets/Prefab/New/Room/RoomNew-{id}-* Variant.prefab')
    if not ps:print(id,'PREFAB YOK');continue
    t=open(ps[0],encoding='utf-8').read();w,h=d['w'],d['h'];err=[]
    cells=collections.defaultdict(dict)
    for i,a,v in re.findall(r"propertyPath: '?m_Tiles\.Array\.data\[(\d+)\]\.first\.([xy])'?\s+value: (-?\d+)",t):cells[i][a]=int(v)
    have={(c.get('x',0),c.get('y',0)) for c in cells.values()}
    have|={(int(a),int(b)) for a,b in re.findall(r'- first: \{x: (-?\d+), y: (-?\d+), z: 0\}',t)}
    want={(x-w//2,y-h//2) for r in d['solid'] for x in range(r[0],r[0]+r[2]) for y in range(r[1],r[1]+r[3]) if 0<=x<w and 0<=y<h}
    boy=[int(v) for v in re.findall(r"propertyPath: '?m_Tiles\.Array\.size'?\s+value: (\d+)",t)]
    if want-have=={(0,0)} and len(want) in boy:have.add((0,0)) # (0,0) varsayilan deger, dosyaya yazilmaz
    if have!=want:
        a,b=want-have,have-want
        err.append(f'karo eksik {len(a)} fazla {len(b)} (var {len(have)}, olmali {len(want)}) orn {sorted(a)[:2]} {sorted(b)[:2]}')
    cnt=collections.Counter(names.get(g,g[:6]) for g in re.findall(r'm_SourcePrefab: \{fileID: \d+, guid: (\w+)',t))
    for k,n in(('Acid',len(d.get('acid',[]))),('SpikePath',len(d.get('spikes',[]))),('OneWayPlatform',len(d.get('oneway',[]))),('Node-Normal',sum(1 for q in d.get('nodes',[]) if not(isinstance(q,dict) and (q.get('turn') or q.get('spin'))))),('MovingDeath',sum(q['k'] in('box','cir') for q in d.get('haz',[]))),('RotatingDeath Variant',sum(q['k']=='orb' for q in d.get('haz',[]))),('SegmentedBreakablePlatform',len(d.get('brk',[]))),('LaunchPad-LiquidLight',len(d.get('pads',[]))),('LaunchPad-LiquidLight-Triangle',len(d.get('tpads',[]))),('Collectable-Keyshard',len(d.get('keys',[]))),('Door',('door' in d)+len(d.get('tdoors',[]))),*[(n,sum(1 for q in d.get('nodes',[]) if isinstance(q,dict) and f(q))) for n,f in(('Node-Spiral',lambda q:q.get('spin') and not q.get('rev')),('Node-SpiralReversing',lambda q:q.get('spin') and q.get('rev')),('Node-GravityFlip',lambda q:q.get('turn')=='flip'),('Node-EventTrigger',lambda q:q.get('turn')=='door'))],('ClockworkSun','sun' in d),('WrappingPlatformManager',sum(1 for q in d.get('wrap',[]) if not q.get('pad'))),('WrappingLaunchPadManager Variant',sum(1 for q in d.get('wrap',[]) if q.get('pad'))),('SwapBlockPair',len(d.get('swap',[]))),('LaunchPad-LiquidLight-Circle',len(d.get('cpads',[]))),('Collectable-Star','star' in d),('FairyJar',len(d.get('jars',[]))),('GravityZone',len(d.get('zones',[])))):
        if cnt.get(k,0)!=int(n):err.append(f'{k}: {cnt.get(k,0)} / {int(n)}')
    def ov(p):
        m=re.findall(r"propertyPath: "+p+r"\s+value: ([^\n]+)",t);return m
    if str(id) not in ov('roomId'):err.append(f'roomId {ov("roomId")}')
    sz=(ov(r'm_Size\.x')+['?'],ov(r'm_Size\.y')+['?'])
    if str(w) not in sz[0] or str(h) not in sz[1]:err.append(f'oda kutusu {sz[0][:3]} {sz[1][:3]}')
    if 'fileID: 0, guid: 0' in t or 'm_Script: {fileID: 0}' in t:err.append('eksik script')
    print(id,d['name'],'TUTTU' if not err else err,'| onceki',ov('previousRoomId'),'|',{k:v for k,v in cnt.items() if k not in('Acid','SpikePath','OneWayPlatform','Node-Normal')})
