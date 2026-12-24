import sys,typing,types
m=types.ModuleType("PIL._typing");m.__getattr__=lambda n:typing.Any
sys.modules["PIL._typing"]=m
from PIL import Image
import numpy as np, json, base64, io
from scipy import ndimage as N
S,src=sys.argv[1:3]
a=np.array(Image.open(src).convert('RGB')).astype(int);r,g,b=a[...,0],a[...,1],a[...,2]
green=(g>150)&(g-r>60)&(g-b>60)
lab,n=N.label(~green);boxes=[(i+1,s) for i,s in enumerate(N.find_objects(lab)) if (lab[s]==i+1).sum()>20000]
boxes.sort(key=lambda t:(round(t[1][0].start/330),t[1][1].start))
print(n,len(boxes),[(s[0].start,s[0].stop,s[1].start,s[1].stop) for _,s in boxes])
names=['acik','yumruk','duz','isaret','tamam','tutus'];names=[x+'-dis' for x in names]+[x+'-ic' for x in names]
INK,WH,LI=(43,20,16),(255,255,255),(207,200,224)
out={}
full=[]
for (i,s),nm in zip(boxes,names):
  sub=a[s];mk=lab[s]==i
  lum=sub.sum(2);ink=(lum<240)&mk
  hand=N.binary_fill_holes(N.binary_opening(ink,iterations=2)|ink)  # krem dışta kalır
  l2,k=N.label(hand);sz=N.sum(hand,l2,range(1,k+1));hand=l2==1+int(np.argmax(sz))
  lil=hand&~ink&(sub[...,1]<238)
  ys,xs=np.where(hand);y0,y1,x0,x1=ys.min(),ys.max()+1,xs.min(),xs.max()+1
  full.append((nm,hand[y0:y1,x0:x1],ink[y0:y1,x0:x1],lil[y0:y1,x0:x1]))
for W,M in [(w,m) for m in(1,2,4) for w in(17,21,26)]:
  B=W;W=W*M
  sc=W/350.
  for nm,h,k,l in full:
    H,WW=h.shape;w=int(np.ceil(WW*sc))+2;hh=int(np.ceil(H*sc))+2
    def cov(m):
      o=np.zeros((hh,w));Y,X=np.where(m);yy=((Y+.5)*sc+(hh-H*sc)/2).astype(int);xx=((X+.5)*sc+(w-WW*sc)/2).astype(int);np.add.at(o,(yy,xx),sc*sc);return o
    ch,ck,cl=cov(h),cov(k),cov(l);sil=ch>.5
    inner=N.binary_erosion(sil);edge=sil&~inner
    img=np.zeros((hh,w,4),np.uint8)
    img[sil]=WH+(255,);img[inner&(cl>.45)]=LI+(255,)
    t=.42 if W>=17 else .47
    img[inner&(ck>t)]=INK+(255,);img[edge]=INK+(255,)
    if W<26 and M==1:
      kk=(img[...,0]==43)&sil;l3,c=N.label(kk,np.ones((3,3)))
      for q in range(1,c+1):
        m3=l3==q
        if not (m3&edge).any() and m3.sum()<=4: img[m3]=WH+(255,)
    im=Image.fromarray(img);bio=io.BytesIO();im.save(bio,'PNG')
    out.setdefault(f'{B}x{M}',{})[nm]={'w':w,'h':hh,'src':'data:image/png;base64,'+base64.b64encode(bio.getvalue()).decode()}
json.dump(out,open(S+'/eller2.json','w'))
