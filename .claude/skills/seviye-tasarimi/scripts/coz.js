// Oda cozucu: node coz.js oda.json [saniye] [--yok dash,node,duvar] [--hedef x,y,w,h]
// rl=1: havada tutununca ip kisalmaz (NormalState: yalniz kenardan yuruyup dusunce kisalir; o durum burada yok).
// Nisan ve hit-stop yok, tuslar kusursuz: 'gecti' yalniz bir yolun var oldugunu gosterir.
// Go-Explore: rastgele tuslarla gezer, yeni bolgeleri saklar. Basitlestirilmis hareket (PlayerStats degerleri).
const fs=require('fs');
const txt=fs.readFileSync('Assets/Scripts/New-Scripts/Player/SO/PlayerStats.asset','utf8');const C={};
for(const m of txt.matchAll(/^  (\w+): (-?[\d.]+)\s*$/gm))C[m[1]]=+m[2];
const DT=1/60,arg=process.argv.slice(2),R=JSON.parse(fs.readFileSync(arg[0],'utf8')),SEC=+(arg[1]||20);
const opt=n=>{const i=arg.indexOf(n);return i<0?null:arg[i+1]};
const NO=new Set((opt('--yok')||'').split(','));let seed=+(opt('--tohum')||1);
const rnd=()=>{seed|=0;seed=seed+0x6D2B79F5|0;let t=Math.imul(seed^seed>>>15,1|seed);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const A=k=>R[k]||[],HB=.5,EX=opt('--hedef')?opt('--hedef').split(',').map(Number):R.exit;
let kill=[...A('acid'),...A('death')];for(const s of A('spikes')){const t=.42,g=0;kill.push(s.f=='R'?[s.x,s.y+g,t,s.len-2*g]:s.f=='L'?[s.x-t,s.y+g,t,s.len-2*g]:s.f=='U'?[s.x+g,s.y,s.len-2*g,t]:[s.x+g,s.y-t,s.len-2*g,t])}
let solid=A('solid'),mov=A('mov'),trig=A('trig'),haz=A('haz'),onew=A('oneway'),pads=NO.has('ped')?[]:A('pads'),nodes=NO.has('node')?[]:A('nodes'),keys=A('keys'),brk=A('brk'),tpads=A('tpads'),cpads=NO.has('ped')?[]:A('cpads'),tdoors=A('tdoors'),star=R.star,door=R.door;
const zones=A('zones');
// akan bant: {a,b,w,h,v,n,pad?}; uca varan basa atlar. pad:1 ise parcalar yukari atan ped
const wpads=[];mov=mov.slice();for(const q of A('wrap')){if(NO.has(q.pad?'ped':'bant'))continue;const L=Math.hypot(q.b[0]-q.a[0],q.b[1]-q.a[1]);for(let i=0;i<q.n;i++)(q.pad?wpads:mov).push({wr:1,a:q.a,b:q.b,w:q.w,h:q.h,L,off:i*L/q.n,v:q.v,T:L/q.v})}
// takas blogu: hucre 0=a dolu,1=b dolu,2=b bekliyor,3=a bekliyor; +4 bu dash'te tasindi
const CS=.25,SW=A('swap').map(q=>({a:q.a,b:q.b,c:Math.round(q.a[2]/CS),r:Math.round(q.a[3]/CS)}));
function swRects(s,S){SW.forEach((q,k)=>{const G=s.sw[k];for(const [F,f] of[[q.a,0],[q.b,1]]){const x0=Math.max(0,Math.floor((s.x-2.5-F[0])/CS)),x1=Math.min(q.c,Math.ceil((s.x+2.5-F[0])/CS)),y0=Math.max(0,Math.floor((s.y-1.5-F[1])/CS)),y1=Math.min(q.r,Math.ceil((s.y+3-F[1])/CS));
 for(let y=y0;y<y1;y++){let a=-1;for(let x=x0;x<=x1;x++){const on=x<x1&&(G[y*q.c+x]&3)===f;if(on&&a<0)a=x;if(!on&&a>=0){S.push([F[0]+a*CS,F[1]+y*CS,(x-a)*CS,CS]);a=-1}}}}})}
function swResolve(s){SW.forEach((q,k)=>{if(!s.pe)return;let left=0;const G=s.sw[k];for(let i=0;i<G.length;i++){const v=G[i]&3;if(v<2)continue;const F=v==2?q.b:q.a,x=F[0]+(i%q.c)*CS,y=F[1]+Math.floor(i/q.c)*CS;if(ov(s.x,s.y,1,[x-.02,y-.02,CS+.04,CS+.04]))left++;else G[i]=(G[i]&4)|(v==2?1:0)}s.pe=left})}
function swCarve(s,dx,dy,go){let hit=0;const e=.015,P=[];for(let i=0;i<=4;i++)P.push([s.x+dx*i/4,s.y+dy*i/4]);P.push([s.x+dx,s.y]);
 SW.forEach((q,k)=>{const G=s.sw[k];for(const [px,py] of P)for(const [F,f] of[[q.a,0],[q.b,1]]){const x0=Math.max(0,Math.floor((px-HB-e-F[0])/CS)),x1=Math.min(q.c-1,Math.ceil((px+HB+e-F[0])/CS)-1),y0=Math.max(0,Math.floor((py+(dy<0?-e:1e-4)-F[1])/CS)),y1=Math.min(q.r-1,Math.ceil((py+1+e-F[1])/CS)-1);
  for(let y=y0;y<=y1;y++)for(let x=x0;x<=x1;x++){const i=y*q.c+x,v=G[i];if((v&3)!==f)continue;hit=1;if(!go||v&4)continue;const T=f?q.a:q.b,cx=T[0]+x*CS,cy=T[1]+y*CS,oc=ov(s.x,s.y,1,[cx-.02,cy-.02,CS+.04,CS+.04]);G[i]=4|(oc?(f?3:2):(f?0:1));if(oc)s.pe=1;s.sc+=f?-1:1}}});return hit}
const tri=(t,T,p)=>{let u=(((t+(p||0))%T)+T)%T/(T/2);return u<=1?u:2-u};
const accU=(t,q)=>{t%=q[0]+q[1]+q[2];if(t<=q[0])return(t/q[0])**2;if(t<=q[0]+q[1])return 1;return(1-(t-q[0]-q[1])/q[2])**2};
trig.forEach(m=>{if(m.acc)m.T=m.acc[0]+m.acc[1]+m.acc[2]});let jars=NO.has('kelebek')?[]:A('jars');
const mp=(m,t)=>{if(m.wr){const u=(((m.v*t+m.off)%m.L)+m.L)%m.L/m.L;return[m.a[0]+(m.b[0]-m.a[0])*u,m.a[1]+(m.b[1]-m.a[1])*u]}const u=m.acc?accU(t,m.acc):tri(t,m.T,m.ph);return[m.a[0]+(m.b[0]-m.a[0])*u,m.a[1]+(m.b[1]-m.a[1])*u]};
const hp=(h,t)=>{if(h.k=='orb'){const a=(h.ang||0)*Math.PI/180+(h.cw?-1:1)*2*Math.PI*(t/h.T);return[h.c[0]+h.R*Math.cos(a),h.c[1]+h.R*Math.sin(a)]}return h.b?mp(h,t):h.a};
const ov=(x,y,hh,r)=>x+HB>r[0]+1e-6&&x-HB<r[0]+r[2]-1e-6&&y+hh>r[1]+1e-6&&y<r[1]+r[3]-1e-6;
// durum: x merkez, y AYAK
function init(){const s={x:R.start[0],y:R.start[1],vx:0,vy:0,t:0,m:0,dash:1,st:C.ClimbMaxStamina,g:1,coy:0,hold:0,jh:0,lock:0,ldx:0,dt:0,ddx:0,ddy:0,cd:0,w:0,n:-1,rl:0,L:0,nv:0,duck:0,slide:0,k:0,star:0,tt:trig.map(()=>-1),bt:brk.map(b=>Array(b.n).fill(-1)),dg:0,since:0,pd:0,wp:0,sl:1,sa:0,sd:0,lk:0,gs:1,m:-1,La:0,Lb:0,sg:1,bh:0,zf:0,ta:0,tf:0,od:tdoors.reduce((a,d,i)=>a|(d[4]?1<<i:0),0),jr:jars.map(()=>-9),sw:SW.map(q=>new Uint8Array(q.c*q.r)),sc:0,pe:0};return s}
const clone=s=>{const o=Object.assign({},s);o.tt=s.tt.slice();o.jr=s.jr.slice();if(SW.length)o.sw=s.sw.map(a=>a.slice());o.bt=s.bt.map(a=>a.slice());return o};
function boxes(s,t){ // hareketli katilar
 const o=[];for(const m of mov){const p=mp(m,t);o.push([p[0]-m.w/2,p[1]-m.h/2,m.w,m.h])}
 trig.forEach((m,i)=>{const p=s.tt[i]<0?m.a:mp(m,s.tt[i]);o.push([p[0]-m.w/2,p[1]-m.h/2,m.w,m.h])});return o}
const np=(s,i)=>{const n=nodes[i];if(n.p)return n.p;if(n.trig===undefined)return n.a?mp(n,s.t):n;const m=trig[n.trig],p=s.tt[n.trig]<0?m.a:mp(m,s.tt[n.trig]);return[p[0]+n.off[0],p[1]+n.off[1]]};
function los(ax,ay,bx,by,X){for(const r of X?solid.concat(X):solid){let t0=0,t1=1;const d=[bx-ax,by-ay],a=[ax,ay];let ok=true;for(let i=0;i<2;i++){const lo=r[i],hi=r[i]+r[i+2];if(Math.abs(d[i])<1e-9){if(a[i]<=lo||a[i]>=hi){ok=false;break}}else{let u=(lo-a[i])/d[i],v=(hi-a[i])/d[i];if(u>v)[u,v]=[v,u];t0=Math.max(t0,u);t1=Math.min(t1,v);if(t0>=t1){ok=false;break}}}if(ok)return false}return true}
function step(s,I){ // I:{dx,dy,j(yeni bas),jh,d,gr,h(node idx+1),rel} -> true yasiyor
 const t0=s.t;s.t+=DT;const M0=boxes(s,t0);
 for(let i=0;i<trig.length;i++)if(s.tt[i]>=0){s.tt[i]+=DT;if(s.tt[i]>=trig[i].T)s.tt[i]=-1}
 const M1=boxes(s,s.t);const hh=()=>s.duck?C.DuckHeightRatio:1;
 // tasima
 let cdx=0;
 for(let i=0;i<M1.length;i++){const a=M0[i],b=M1[i],dx=b[0]-a[0],dy=b[1]-a[1];if(!dx&&!dy||Math.abs(dx)+Math.abs(dy)>1.5)continue;
  const top=s.g&&Math.abs(s.y-(a[1]+a[3]))<.06&&s.x+HB>a[0]&&s.x-HB<a[0]+a[2];
  const cl=s.w&&s.y<a[1]+a[3]&&s.y+1>a[1]&&Math.abs(s.w>0?s.x+HB-a[0]:s.x-HB-a[0]-a[2])<.16;
  if(top||cl){s.x+=dx;s.y+=dy;cdx+=dx}
  else if(ov(s.x,s.y,hh(),b)){ // it
   if(ov(s.x,s.y,hh(),[a[0]-.0,b[1],a[2],b[3]])||Math.abs(dy)>Math.abs(dx)){if(dy>0&&s.y+hh()/2>b[1]+b[3]/2)s.y=b[1]+b[3];else if(s.y+hh()/2<b[1]+b[3]/2)s.y=b[1]-hh()-1e-4;else s.y=b[1]+b[3]}
   else s.x=dx>0?b[0]+b[2]+HB+1e-4:b[0]-HB-1e-4}}
 const S=solid.concat(M1);brk.forEach((b,i)=>{for(let j=0;j<b.n;j++)if(s.bt[i][j]<0)S.push([b.x+j,b.y-1,1,1])});
 if(door&&s.k!=(1<<keys.length)-1)S.push(door);tdoors.forEach((d,i)=>{if(!(s.od>>i&1))S.push(d)});const S0=S.length;if(SW.length){if(s.pe)swResolve(s);swRects(s,S)}
 if(cdx)for(const q of S)if(!M1.includes(q)&&ov(s.x,s.y+.02,hh()-.04,q)){s.x=cdx>0?q[0]-HB:q[0]+q[2]+HB;break} // bant duvara itince oyuncu durur
 for(const r of S)if(ov(s.x,s.y+.02,hh()-.04,[r[0]+.02,r[1],r[2]-.04,r[3]]))return false; // ezildi
 const hitS=(x,y,h)=>{for(const r of S)if(ov(x,y,h,r))return r;return null};
 if(s.lock>0)s.lock-=DT;if(s.cd>0)s.cd-=DT;if(s.pd>0)s.pd-=DT;s.jh=Math.max(0,s.jh-DT);if(I.j)s.jh=C.JumpBufferDuration;
 const wallAt=d=>{for(const r of S)if(s.y<r[1]+r[3]-.05&&s.y+hh()>r[1]+.05){const g=d>0?r[0]-(s.x+HB):(s.x-HB)-(r[0]+r[2]);if(g>-.05&&g<C.WallJumpCheckDistance)return g}return null};
 if(s.lk>0)s.lk-=DT;if(s.g){s.sl=1;s.dash=s.cd<=0?1:s.dash;s.st=C.ClimbMaxStamina;s.coy=C.CoyoteTimeDuration}else s.coy-=DT;
 // kanca
 if(I.h&&s.n<0&&s.dt<=0&&s.sd<=0&&s.lk<=0){const n=np(s,I.h-1),dx=n[0]-s.x,dy=n[1]-s.y-.5,L=Math.hypot(dx,dy);if(L<=9.9&&L>.6&&los(s.x,s.y+.5,n[0],n[1],M1)){s.n=I.h-1;s.ta=0;s.tf=0;s.sg=1;s.L=L;s.rl=1;s.ls=0;s.lg=s.gs;s.dash=1;s.w=0;s.duck=0;s.nv=(s.vx*dy-s.vy*dx)/L}}
 if(s.n>=0){const n=np(s,s.n),n0=np({tt:s.tt.map(v=>v<0?v:Math.max(0,v-DT)),t:s.t-DT},s.n),nd=[n[0]-n0[0],n[1]-n0[1]];
  if(s.sa>0){s.sa-=DT;const L=Math.hypot(s.sx,s.sy);s.x+=nd[0];s.y+=nd[1];s.vx=-s.sx/L*C.SlingshotAnticipationSpeed;s.vy=-s.sy/L*C.SlingshotAnticipationSpeed;const ok=move(s,S,I);if(s.sa<=1e-6){s.sa=0;const a=n[0]-s.x,b=n[1]-s.y-.5,q=Math.hypot(a,b)||1;s.sx=a/q;s.sy=b/q;s.sd=C.SlingDashDuration;s.n=-1;s.w=0}return ok}
  if(I.sl&&s.sl&&!NO.has('sapan')){s.sl=0;s.sa=C.SlingshotAnticipationDuration;s.sx=n[0]-s.x;s.sy=n[1]-s.y-.5;s.g=0;s.coy=0;s.jh=0;s.hold=0;return post(s)}
  s.x+=nd[0];s.y+=nd[1];if(hitS(s.x,s.y,1)){s.x-=nd[0];s.y-=nd[1];s.n=-1;s.vx=s.vy=0;return post(s)}
  if(!los(s.x,s.y+.5,n[0],n[1],M1)){s.n=-1;s.g=0;return post(s)}
  // cift kanca (yalniz "cift":1 odalarda): iki yay, dusuk yercekimi
  if(I.h&&s.m<0&&I.h-1!==s.n){const b=np(s,I.h-1),L=Math.hypot(b[0]-s.x,b[1]-s.y-.5);if(L<=9.9&&L>.6&&los(s.x,s.y+.5,b[0],b[1],M1)){s.m=I.h-1;s.La=Math.hypot(n[0]-s.x,n[1]-s.y-.5);s.Lb=L;s.dash=1;return post(s)}}
  if(s.m>=0){const b=np(s,s.m);if(I.rel){s.n=s.m=-1;s.g=0;s.coy=0;s.hold=0;s.jh=0;return post(s)}
   if(I.r1){if(I.r1==1)s.n=s.m;s.m=-1;const q=np(s,s.n),dx=q[0]-s.x,dy=q[1]-s.y-.5,L=Math.hypot(dx,dy)||1;s.L=L;s.rl=1;s.ls=0;s.lg=s.gs;s.ta=0;s.tf=0;s.sg=1;s.nv=(s.vx*dy-s.vy*dx)/L;return post(s)}
   s.vy-=C.SwingGravity*DT;s.vx+=I.dx*C.DualSwingForceMultiplier*DT;
   for(const [q,L0] of[[n,s.La],[b,s.Lb]]){const dx=q[0]-s.x,dy=q[1]-s.y-.5,L=Math.hypot(dx,dy)||1;if(L>L0){const f=((L-L0)*C.DualSpringStiffness-(s.vx*dx+s.vy*dy)/L*C.DualSpringDamping)*DT;s.vx+=dx/L*f;s.vy+=dy/L*f}}
   const x=s.x+s.vx*DT,y=s.y+s.vy*DT;if(hitS(x,y,1)){s.n=s.m=-1;s.g=0;return post(s)}s.x=x;s.y=y;s.g=0;return post(s)}
  if(I.rel){const Q=nodes[s.n];if(Q.spin&&s.nv*Q.spin*s.sg>=.5*(Q.v||32)){const q=Math.hypot(s.vx,s.vy)||1;s.vx*=1+C.SpiralExitBoost/q;s.vy*=1+C.SpiralExitBoost/q;s.bh=C.SpiralExitHoldTime}s.n=-1;s.vx+=nd[0]/DT;s.vy+=nd[1]/DT;s.g=0;s.coy=0;s.hold=0;s.jh=0}
  else{if(s.rl<1){const q=Math.min(1-s.rl,DT/C.TetherReelTime);s.rl+=q;s.L=Math.max(1,s.L-q)}
   {const sd=Math.sign(I.dx);if(!sd||sd!==s.ls)s.lg=s.gs;s.ls=sd}const lf=s.lg===s.gs?1:-1;const sub=4,h=DT/sub;let x=s.x,y=s.y+.5;for(let i=0;i<sub;i++){let dx=n[0]-x,dy=n[1]-y,L=Math.hypot(dx,dy)||1;const tx=dy/L,ty=-dx/L;let f=I.dx*lf*C.SwingForceMultiplier*h,p=s.nv+f;
     if(Math.abs(p)>C.MaxSwingSpeed&&Math.abs(p)>Math.abs(s.nv))p=Math.abs(s.nv)>C.MaxSwingSpeed?s.nv:Math.sign(p)*C.MaxSwingSpeed;
     const Q=nodes[s.n];if(Q.spin){const w=Q.spin*s.sg,st=I.dx*tx*w>.3?1:I.dx*tx*w<-.3?-1:I.dy*ty*w>.3?1:I.dy*ty*w<-.3?-1:0,tv=w*(Q.v||32)*(1+C.SpiralInputInfluence*st);p=s.nv-C.CoreGravity*ty*h;if(p*w<0)p+=w*C.SpiralOpposeAccel*h;else if(p*w<tv*w)p+=w*Math.min(C.SpiralDriveAccel*h,tv*w-p*w);s.nv=p}else s.nv=p-C.CoreGravity*ty*h;x+=s.nv*tx*h;y+=s.nv*ty*h;dx=x-n[0];dy=y-n[1];L=Math.hypot(dx,dy);x=n[0]+dx/L*s.L;y=n[1]+dy/L*s.L;s.vx=s.nv*(-dy/L);s.vy=s.nv*(dx/L);
     if(hitS(x,y-.5,1)){if(s.cc)s.cc=0;s.n=-1;x=s.x;y=s.y+.5;break}}
   {const q=nodes[s.n];if(q&&q.rev){s.ta+=s.nv*DT/Math.max(.5,s.L);if(Math.abs(s.ta)>=2*Math.PI&&s.ta*q.spin*s.sg>0){s.sg=-s.sg;s.ta=0}}if(q&&q.turn){s.ta+=s.nv*DT/Math.max(.5,s.L);if(Math.abs(s.ta)>=2*Math.PI&&!s.tf){s.tf=1;if(q.turn=='flip')s.zf^=1;for(const i of q.open||[])s.od|=1<<i;for(const i of q.close||[])s.od&=~(1<<i)}}}
   s.x=x;s.y=y-.5;s.g=0;return post(s)}}
 if(s.sd>0){s.sd-=DT;s.w=0;s.duck=0;s.vx=s.sx*C.SlingDashSpeed;s.vy=s.sy*C.SlingDashSpeed;const px=s.x,py=s.y,ok=move(s,S,I);if(Math.hypot(s.x-px,s.y-py)<C.SlingDashSpeed*DT*.5){s.sd=0;s.lk=C.SlingshotGrappleLockout}else if(s.sd<=1e-6){s.sd=0;s.lk=C.SlingshotGrappleLockout;s.vx=s.sx*C.SlingEndSpeed;s.vy=s.sy*C.SlingEndSpeed*(s.sy>0?C.EndDashUpMult:1)}return ok}
 // dash
 if(I.d&&s.dash&&s.dt<=0&&s.cd<=0&&!NO.has('dash')&&(I.dx||I.dy)){const q=Math.hypot(I.dx,I.dy);s.ddx=I.dx/q;s.ddy=I.dy/q;s.dt=C.DashDuration;s.dash=0;s.cd=C.DashRefillCooldown+C.DashDuration;s.w=0;s.dg=s.g;s.duck=0;if(SW.length)for(const G of s.sw)for(let i=0;i<G.length;i++)G[i]&=3}
 if(s.dt>0){s.dt-=DT;const v=C.DashDistance/C.DashDuration;s.vx=s.ddx*v;s.vy=s.ddy*v;let kk=1;if(SW.length){if(!NO.has('takas')){if(swCarve(s,s.vx*DT,s.vy*DT,0))kk=C.DashMaterialSpeedMultiplier;s.vx*=kk;s.vy*=kk;swCarve(s,s.vx*DT,s.vy*DT,1)}S.length=S0;swRects(s,S)}
  if(s.jh>0&&(s.g||s.coy>0)&&s.ddy<=0&&s.ddx&&!NO.has('super')){const hy=s.ddy<0;s.vx=Math.sign(s.ddx)*(hy?C.HyperSpeedX:C.SuperJumpH);s.vy=C.JumpSpeed*(hy?C.HyperJumpYMultiplier:1);s.hold=C.JumpHoldTime;s.dt=0;s.jh=0;s.coy=0;s.g=0;s.hs=s.vy;return move(s,S,I)}
  jars.forEach((j,i)=>{if(s.jr[i]>=0)return;const X=s.vx*DT,Y=s.vy*DT,h=s.duck?C.DuckHeightRatio:1;
   if(Math.min(s.x,s.x+X)-HB<j[0]+.8&&Math.max(s.x,s.x+X)+HB>j[0]-.8&&Math.min(s.y,s.y+Y)<j[1]+1&&Math.max(s.y,s.y+Y)+h>j[1]-1&&X*(j[0]-s.x)+Y*(j[1]-s.y-h/2)>0){s.jr[i]=s.t;s.sl=1}});
  if(s.dt<=1e-6){s.dt=0;const e=C.EndDashSpeed*kk;s.vx=s.ddx*e;s.vy=s.ddy*e*(s.ddy>0?C.EndDashUpMult:1)}
  return move(s,S,I)}
 // duvar
 if(!NO.has('duvar')&&I.gr&&s.st>0&&!s.w&&s.vy<=C.JumpSpeed*.99&&s.lock<=0){for(const d of[1,-1]){const g=wallAt(d);if(g!==null&&g<=.16&&(I.dx==d||g<.02)){s.w=d;s.x+=d*(g-.001);s.vx=0;s.vy=0;break}}}
 if(s.w){const d=s.w,g=wallAt(d);
  if(!I.gr||s.st<=0){s.w=0}
  else if(g===null||g>.2){s.w=0;if(I.dy>0){s.vy=C.ClimbHopY;s.vx=d*C.ClimbHopX;s.lock=.12;s.ldx=d;s.hold=0;s.hs=0}}
  else if(s.jh>0){s.jh=0;s.w=0;if(I.dx==-d)wj(s,d);else{s.st-=C.ClimbJumpCost;s.vy=C.JumpSpeed;s.hs=s.vy;s.vx=0;s.hold=C.JumpHoldTime;s.lock=.05;s.ldx=0}}
  else{s.x+=d*(g-.001);s.vx=0;s.vy=I.dy>0?C.ClimbUpSpeed:I.dy<0?-C.ClimbDownSpeed:0;s.st-=(I.dy>0?C.ClimbUpCost:C.ClimbStillCost)*DT;return move(s,S,I)}}
 // comelme
 if(s.g&&I.dy<0&&!s.duck)s.duck=1;else if(s.duck&&(!(I.dy<0)||!s.g)&&!hitS(s.x,s.y,1))s.duck=0;
 // ziplama
 if(s.jh>0){if(s.coy>0){s.jh=0;s.coy=0;s.g=0;s.vy=C.JumpSpeed+(s.cv?s.cv[1]:0);s.hs=s.vy;s.vx+=I.dx*C.JumpHBoost+(s.cv?s.cv[0]:0);s.hold=C.JumpHoldTime}
  else for(const d of[1,-1])if(s.lock<=0&&wallAt(d)!==null&&!s.g){s.jh=0;wj(s,d);break}}
 // yatay
 let dx=s.lock>0?s.ldx:I.dx;if(s.duck&&s.g)dx=0;
 {if(s.bh>0)s.bh=s.g?0:s.bh-DT;const am=s.g?1:C.AirMult,tg=C.MaxRun*dx,over=dx&&Math.abs(s.vx)>C.MaxRun&&Math.sign(s.vx)==dx;const acc=(over?C.RunReduce:s.duck&&s.g?C.DuckFriction:C.RunAccel)*am*DT;if(!(s.lock>0&&s.ldx)&&!(s.bh>0&&(!dx||over)))s.vx=Math.abs(tg-s.vx)<=acc?tg:s.vx+Math.sign(tg-s.vx)*acc}
 // dikey
 if(!s.g){let mf=C.MaxFall;const wd=I.dx&&wallAt(I.dx);if(I.dx&&wd!==null&&wd<.05&&s.vy<=0&&!NO.has('duvar')){s.slide+=DT;mf=C.WallSlideStartMax+(C.MaxFall-C.WallSlideStartMax)*Math.min(1,s.slide/C.WallSlideTime)}else{const tg=I.dy<0&&s.vy<=-C.MaxFall+1e-6?C.FastMaxFall:C.MaxFall;s.mf=s.mf||C.MaxFall;s.mf+=Math.max(-C.FastMaxAccel*DT,Math.min(C.FastMaxAccel*DT,tg-s.mf));mf=s.mf}
  const half=I.jh&&Math.abs(s.vy)<C.HalfGravThreshold,g=C.CoreGravity*(half?.5:1)*DT;s.vy=s.vy>-mf?Math.max(-mf,s.vy-g):Math.min(-mf,s.vy+g);
  if(s.hold>0){if(I.jh||s.pd>0){s.vy=Math.max(s.vy,s.hs);s.hold-=DT}else s.hold=0}}
 else s.slide=0;
 return move(s,S,I)}
function wj(s,d){s.vx=-d*C.WallJumpHSpeed;s.vy=C.JumpSpeed;s.hs=s.vy;s.hold=C.JumpHoldTime;s.lock=C.WallJumpForceTime;s.ldx=-d;s.w=0;s.slide=0}
function move(s,S,I){const h=s.duck?C.DuckHeightRatio:1;const n=Math.max(1,Math.ceil(Math.max(Math.abs(s.vx),Math.abs(s.vy))*DT/.45));let gx=s.vx*DT/n,gy=s.vy*DT/n;const y0=s.y;
 for(let q=0;q<n;q++){s.x+=gx;for(const r of S)if(ov(s.x,s.y,h,r)){const up=r[1]+r[3]-s.y;if(up>0&&up<=.25&&s.vy<=0&&s.dt>0){s.y=r[1]+r[3];continue}s.x=gx>0?r[0]-HB:r[0]+r[2]+HB;s.vx=0;gx=0;if(s.dt>0&&!s.ddy)s.dt=0}
  const py=s.y;s.y+=gy;for(const r of S)if(ov(s.x,s.y,h,r)){if(gy<=0){if(r[1]+r[3]-py>.6)return false;s.y=r[1]+r[3]}else{const l=s.x+HB-r[0],rr=r[0]+r[2]-s.x+HB;if(l<=.25){s.x=r[0]-HB;continue}if(rr<=.25){s.x=r[0]+r[2]+HB;continue}s.y=r[1]-h;s.hold=0}s.vy=0;gy=0}
  if(gy<0)for(const o of onew)if(s.x+HB>o[0]&&s.x-HB<o[0]+o[2]&&py>=o[1]-1e-6&&s.y<=o[1]){s.y=o[1];s.vy=0;gy=0}
  if(dead(s))return false}
 // yerde mi
 s.g=0;s.cv=null;if(s.vy<=0&&!s.w&&!(s.dt>0&&s.ddy>0)){const e=.03;for(const r of S)if(s.x+HB>r[0]+1e-6&&s.x-HB<r[0]+r[2]-1e-6&&Math.abs(s.y-r[1]-r[3])<e){s.g=1;s.y=r[1]+r[3]}for(const o of onew)if(s.x+HB>o[0]&&s.x-HB<o[0]+o[2]&&Math.abs(s.y-o[1])<e)s.g=1}
 if(s.g){s.vy=0;const B=boxes(s,s.t),P=boxes(s,s.t-DT);for(let i=0;i<B.length;i++){const b=B[i];if(Math.abs(s.y-b[1]-b[3])<.05&&s.x+HB>b[0]&&s.x-HB<b[0]+b[2]){if(i<mov.length){if(Math.abs(b[0]-P[i][0])+Math.abs(b[1]-P[i][1])<1.5)s.cv=[(b[0]-P[i][0])/DT,Math.max(0,(b[1]-P[i][1])/DT)]}else if(s.tt[i-mov.length]<0)s.tt[i-mov.length]=0}}
  brk.forEach((b,i)=>{if(Math.abs(s.y-b.y)<.05)for(let j=0;j<b.n;j++)if(s.x+HB>b.x+j&&s.x-HB<b.x+j+1&&s.bt[i][j]<0&&!s['q'+i]){s['q'+i]=[s.t,j]}})}
 brk.forEach((b,i)=>{const q=s['q'+i];if(q)for(let j=0;j<b.n;j++)if(s.t>=q[0]+(b.d||.25)+Math.abs(j-q[1])*(b.pr||.15))s.bt[i][j]=1;if(q&&s.t>q[0]+.25+.15*Math.max(q[1],b.n-1-q[1])+3){s['q'+i]=null;s.bt[i].fill(-1)}});
 for(const p of wpads.length?pads.concat(wpads.map(m=>{const c=mp(m,s.t);return[c[0]-m.w/2,c[1]+m.h/2,m.w]})):pads)if(s.vy<=0&&s.x+HB>p[0]&&s.x-HB<p[0]+p[2]&&Math.abs(s.y-p[1])<.25){s.vy=C.LaunchPadSpeed;s.hs=s.vy;s.hold=C.JumpHoldTime;s.pd=.2;s.dash=1;s.sl=1;s.sd=0;s.cd=0;s.st=C.ClimbMaxStamina;s.g=0;s.coy=0;s.dt=0}
 if(!(s.pc>s.t))for(const p of tpads){const u=(s.x-HB*p[2]-p[0])*p[2],v=s.y-p[1];if(u<p[3]&&v>-.1&&Math.max(u,0)+Math.max(v,0)<p[3]&&(s.x+HB*p[2]-p[0])*p[2]>0){const q=C.LaunchPadSpeed*Math.SQRT1_2;s.vx=p[2]*q;s.vy=q;s.hs=q;s.hold=C.JumpHoldTime;s.pd=.2;s.lock=C.LaunchPadLockout;s.ldx=p[2];s.dash=1;s.sl=1;s.cd=0;s.sd=0;s.st=C.ClimbMaxStamina;s.g=0;s.coy=0;s.dt=0;s.w=0;s.pc=s.t+.2;break}}
 if(!(s.pc>s.t))for(const p of cpads){const cx=Math.max(s.x-HB,Math.min(s.x+HB,p[0])),cy=Math.max(s.y,Math.min(s.y+1,p[1]));if(Math.hypot(cx-p[0],cy-p[1])<p[2]+.05){const a=s.x-p[0],b=s.y+.5-p[1],q=Math.hypot(a,b)||1;s.vx=a/q*C.LaunchPadSpeed;s.vy=b/q*C.LaunchPadSpeed;s.hs=s.vy;s.hold=s.vy>0?C.JumpHoldTime:0;s.pd=.2;if(Math.abs(a/q)>.35){s.lock=C.LaunchPadLockout;s.ldx=Math.sign(a)}s.dash=1;s.sl=1;s.cd=0;s.sd=0;s.st=C.ClimbMaxStamina;s.g=0;s.coy=0;s.dt=0;s.w=0;s.pc=s.t+.2;break}}
 return post(s)}
function dead(s){const h=s.duck?C.DuckHeightRatio:1;for(const r of kill)if(ov(s.x,s.y,h,r))return true;for(const z of haz){const p=hp(z,s.t);if(z.k=='box'){if(ov(s.x,s.y,h,[p[0]-z.w/2,p[1]-z.h/2,z.w,z.h]))return true}else{const dx=Math.max(Math.abs(p[0]-s.x)-HB,0),cy=Math.max(s.y,Math.min(s.y+h,p[1])),dy=p[1]-cy;if(dx*dx+dy*dy<z.r*z.r)return true}}return false}
function post(s){if(dead(s))return false;if(s.x<HB){s.x=HB;s.vx=Math.max(0,s.vx)}if(s.x>R.w-HB){s.x=R.w-HB;s.vx=Math.min(0,s.vx)}if(s.y>R.h-1.5){s.y=R.h-1.5;s.vy=Math.min(0,s.vy);s.hold=0}if(s.y<-2)return false;keys.forEach((k,i)=>{if(Math.abs(s.x-k[0])<1&&Math.abs(s.y+.5-k[1])<1)s.k|=1<<i});for(let i=s.wp;i<Math.min(YL.length,s.wp+2);i++){const kk=keys.findIndex(k=>Math.hypot(k[0]-YL[i][0],k[1]-YL[i][1])<.6);if(kk>=0){if(s.k>>kk&1){s.wp=i+1;continue}break}if(Math.hypot(s.x-YL[i][0],s.y+(s.gs<0?.7:.3)-YL[i][1])<(R.wr||1.8)){s.wp=i+1;break}}
if(star&&Math.abs(s.x-star[0])<1&&Math.abs(s.y+.5-star[1])<1)s.star=1;return true}
const H=R.h,mr=r=>[r[0],H-r[1]-r[3],r[2],r[3],...r.slice(4)],mpt=p=>[p[0],H-p[1],...p.slice(2)];
const mob=m=>{const o={...m};for(const k of['a','b','c'])if(m[k])o[k]=mpt(m[k]);if(m.k=='orb'){o.cw=!m.cw;o.ang=-(m.ang||0)}return o};
const mnode=n=>Array.isArray(n)?mpt(n):n.p?{...n,p:mpt(n.p),spin:n.spin&&-n.spin}:n.off?{...n,off:[n.off[0],-n.off[1]]}:mob(n);
const YOL=(arg.includes('--yildiz')&&R.yolY)||R.yol||[];let YL=YOL;
const WU={solid,mov,trig,haz,onew,pads,nodes,keys,brk,tpads,cpads,tdoors,star,door,kill,jars,YL},WD={solid:solid.map(mr),mov:mov.map(mob),trig:trig.map(mob),haz:haz.map(mob),onew:onew.map(o=>[o[0],H-o[1],o[2]]),pads:[],nodes:nodes.map(mnode),keys:keys.map(mpt),brk:brk.map(b=>({...b,y:H-b.y+1})),tpads:[],cpads:cpads.map(mpt),tdoors:tdoors.map(mr),star:star&&mpt(star),door:door&&mr(door),kill:kill.map(mr),jars:jars.map(mpt),YL:YOL.map(mpt)};
const setW=w=>({solid,mov,trig,haz,onew,pads,nodes,keys,brk,tpads,cpads,tdoors,star,door,kill,jars,YL}=w);
const flip=s=>{s.y=H-s.y-(s.duck?C.DuckHeightRatio:1);s.vy=-s.vy;s.ddy=-s.ddy;if(s.sy)s.sy=-s.sy;s.nv=-s.nv;if(s.hs)s.hs=-s.hs;s.ta=-s.ta;if(s.cv)s.cv=[s.cv[0],-s.cv[1]]};
function stepG(s,I){if(!zones.length)return step(s,I);let ok;if(s.gs<0){flip(s);setW(WD);ok=step(s,{...I,dy:-I.dy});flip(s);setW(WU)}else ok=step(s,I);
 if(ok){let g=1;const h=s.duck?C.DuckHeightRatio:1;zones.forEach(z=>{if(ov(s.x,s.y,h,z)){g=z[4];if(z[5]&&s.zf)g=-g}});if(g!=s.gs){s.gs=g;if(s.g){s.g=0;s.coy=C.CoyoteTimeDuration}s.hold=0}}return ok}
const Ts=[...mov,...haz,...wpads].map(m=>m.T).filter(Boolean),TT=Ts.length?Math.max(...Ts):1;
const key=s=>[s.jr.map(v=>v<0?0:1).join(''),Math.floor(s.x),Math.floor(s.y),s.g?1:s.w?2:s.m>=0?4:s.n>=0?3:0,s.dash,s.wp,s.sl,s.gs,s.zf,s.od,s.sc>>4,s.n>=0&&nodes[s.n].turn?Math.floor(s.ta):0,Math.floor(s.st/28),s.k,s.star,Ts.length?Math.floor(((s.t%TT)/TT)*8):0,s.tt.map(v=>v<0?0:1+Math.floor(v)).join(''),s.n>=0||s.dt>0||s.g?Math.sign(s.vx):Math.round(s.vx/9)+','+Math.round(s.vy/9)].join('|');
const arch=new Map(),list=[];const add=(s,p,a)=>{const k=key(s),o=arch.get(k);if(o){if(s.t<o.s.t-.05){const c={s:clone(s),p,a,v:0};arch.set(k,c);const i=list.indexOf(o);if(i>=0)list[i]=c;const l=by[s.wp],j=l?l.indexOf(o):-1;if(j>=0)l[j]=c}return}const c={s:clone(s),p,a,v:0};arch.set(k,c);list.push(c);(by[s.wp]=by[s.wp]||[]).push(c)};
const by=[];let LOG=[],LOGN=0;const HZ=arg.includes('--hiz');const st=init();if(opt('--basla')){const q=opt('--basla').split(',').map(Number);st.x=q[0];st.y=q[1];st.k=q[2];st.sl=q[3];st.dash=q[4];st.g=0;st.wp=q[5]||0;if(q[6])st.jr=st.jr.map(()=>0)}add(st,null,[]);let best=null,bs=null,n=0,firstT=0;const T0=Date.now(),seen=new Set();const needStar=arg.includes('--yildiz');
const inEx=s=>s.x>=EX[0]&&s.x<=EX[0]+EX[2]&&s.y+.5>=EX[1]&&s.y+.5<=EX[1]+EX[3]&&(!needStar||s.star);
const GUN=+(opt('--gun')||R.sun||1e9);while(Date.now()-T0<SEC*1000){let c=list[list.length*(rnd()<.5?rnd():1-rnd()*rnd()*.4)|0];if(YOL.length&&rnd()<.75){let w=by.length-1;while(w>0&&rnd()<.25)w--;const l=by[w]||list;c=l[rnd()*l.length|0];for(let i=0;i<4;i++){const d=l[rnd()*l.length|0];if(d.v<c.v)c=d}}else for(let i=0;i<3;i++){const d=list[rnd()*list.length|0];if(d.v<c.v)c=d}c.v++;
 if(best&&c.s.t>=best.t||c.s.t>GUN)continue;const s=clone(c.s),acts=[],lg=[[s.x,s.y,s.vx,s.vy,s.t].map(v=>v.toFixed(1)).join(' ')];let I={dx:0,dy:0,jh:0,gr:0};
 for(let seg=0;seg<8;seg++){I={dx:rnd()<.72?(rnd()<.5?1:-1):0,dy:rnd()<.45?(rnd()<.7?1:-1):0,jh:rnd()<.6,gr:rnd()<.45,j:rnd()<.45,d:rnd()<.22,h:nodes.length&&rnd()<.4?1+(rnd()*nodes.length|0):0,rel:rnd()<.5&&s.n>=0,sl:rnd()<.35};if(s.n>=0&&I.sl)I.rel=0;if(R.cift){if(s.m>=0){I.sl=0;I.h=0;I.rel=rnd()<.3;I.r1=I.rel?0:rnd()<.5?1+(rnd()*2|0):0}else if(s.n>=0&&rnd()<.75)I.h=0;if(s.n>=0&&I.h&&s.m<0){I.rel=0;I.sl=0}if(NO.has('cift')&&s.n>=0)I.h=0}else if(s.n>=0)I.h=0;
  let len=2+(rnd()*rnd()*34|0);if(s.w&&rnd()<.45){I={dx:s.w,dy:1,jh:0,gr:1};len=20+(rnd()*110|0)}let ok=true;acts.push([I,len]);for(let f=0;f<len;f++){ok=stepG(s,I);n++;if(n%4==0&&HZ)lg.push([s.x,s.y,s.vx,s.vy,s.t].map(v=>v.toFixed(1)).join(' ')+(s.n>=0?'n':s.sd>0?'s':s.dt>0?'d':''));I.j=0;I.d=0;I.h=0;I.rel=0;I.r1=0;I.sl=0;if(!ok)break;if(inEx(s)&&s.t<=GUN&&(!best||s.t<best.t)){best=clone(s);bs=c;LOG=lg.slice();LOGN=lg.length;if(!firstT)firstT=(Date.now()-T0)/1000}}
  if(!ok)break;seen.add((s.x|0)+','+(s.y|0));add(s,c,null)}}
const tr=[];for(let c=bs;c;c=c.p)tr.push([+c.s.x.toFixed(1),+c.s.y.toFixed(1),+c.s.t.toFixed(1),'k'+c.s.k,'D'+c.s.dash+'S'+c.s.sl+'J'+c.s.jr.map(v=>v<0?1:0).join(''),c.s.g?'yer':c.s.w?'duvar':c.s.n>=0?'node'+c.s.n:'hava']);tr.reverse();
const nr=[...arch.values()].reduce((a,c)=>{const d=Math.hypot(c.s.x-EX[0]-EX[2]/2,c.s.y-EX[1]);return d<a[0]?[d,c.s.x,c.s.y]:a},[1e9]);
console.log(JSON.stringify({oda:R.name,yok:[...NO].join()||'-',yildiz:needStar,gecti:!!best,sure:best&&+best.t.toFixed(1),ilk_sn:+firstT.toFixed(1),rota:YOL.length?(by.length-1)+'/'+YOL.length:'-',adim:n,hucre:arch.size,en_yuksek:list.reduce((a,c)=>Math.max(a,c.s.y),0).toFixed(1),en_yakin:nr.map(v=>+v.toFixed(1))}));
if(best&&arg.includes('--iz'))console.log(tr.filter((q,i)=>i%Math.ceil(tr.length/30)==0||i>tr.length-3).map(q=>q.join(' ')).join(' > '));
if(best&&arg.includes('--hiz')){let o=[];for(const c of LOG.slice(-LOGN))o.push(c);console.log(o.join(' > '))}
if(arg.includes('--harita')){for(let y=R.h-1;y>=0;y--){let l='';for(let x=0;x<R.w;x++)l+=solid.some(r=>x>=r[0]&&x<r[0]+r[2]&&y+.5>=r[1]&&y+.5<r[1]+r[3])?'#':seen.has(x+','+y)?'o':kill.some(r=>x+.5>=r[0]&&x+.5<r[0]+r[2]&&y+.2>=r[1]&&y+.2<r[1]+r[3])?'x':'.';console.log(l)}}
