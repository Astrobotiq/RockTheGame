// Yönlü diken mockup'ının fiziği. Değerler PlayerStats.asset'ten (2026-12-27); sadeleştirilmiş: koşu, zıplama, duvar zıplaması.
// Bant SpikeKillBand.Section (Duvar): gövde + pay × incelme; ince uç 0.8 birim.
const DT=1/60,C={MaxRun:12.857,RunAccel:142.857,AirMult:.65,JumpSpeed:15,JumpHold:.2,Gravity:128.571,HalfGrav:5.714,JumpHBoost:5.714,MaxFall:22.857,SlideMax:2.857,WJump:18.571,WJForce:.16};
const AWAY=.05; // birim/sn: bundan hızlı uzaklaşan yaşar
const N={U:[0,1],D:[0,-1],R:[1,0],L:[-1,0]};
const taper=(e,l)=>{const t=Math.max(0,Math.min(1,e/l));return t*t*(3-2*t)};
const horiz=s=>s.f=='U'||s.f=='D';
function hiAt(s,u){let e=1e9;if(s.o0!==0)e=Math.min(e,u);if(s.o1!==0)e=Math.min(e,s.len-u);return (s.core??.16)+(s.pay??.25)*taper(e,.8)}
function offs(o,t){return o.move?o.move(t):[0,0]}
// Oyuncu kutusu (x orta, y alt, 1×1) dikenin öldürme alanına değiyor mu
function touch(s,x,y,t){const o=offs(s,t),h=horiz(s),sx=s.x+o[0],sy=s.y+o[1];
 const a=Math.max(0,h?x-.5-sx:y-sy),b=Math.min(s.len,h?x+.5-sx:y+1-sy);if(b<=a)return false;
 const m=Math.max(a,Math.min(b,s.len/2)),hi=hiAt(s,m);
 const near=s.f=='U'?y-sy:s.f=='D'?sy-(y+1):s.f=='R'?x-.5-sx:sx-(x+.5);
 return near<hi&&near+1>-.02}
function start(w){return{x:w.p[0],y:w.p[1],vx:w.v?w.v[0]:0,vy:w.v?w.v[1]:0,t:0,f:0,g:!!w.g,hold:w.hold||0,lock:0,ld:0,jp:!!w.held,dead:false}}
function step(w,s,I,rule){ // I:{x:-1..1,j:bool}; rule 'eski' | 'yeni'
 if(s.dead)return s;const px=s.x,py=s.y,press=I.j&&!s.jp;s.jp=I.j;
 const S=w.solids.map(r=>{const o=offs(r,s.t+DT);return{x:r.x+o[0],y:r.y+o[1],w:r.w,h:r.h}});
 const hit=(x,y)=>S.find(r=>x+.5>r.x+1e-6&&x-.5<r.x+r.w-1e-6&&y+1>r.y+1e-6&&y<r.y+r.h-1e-6);
 const at=d=>!!hit(s.x+d*.05,s.y);
 if(press){if(s.g){s.vy=C.JumpSpeed;s.vx+=I.x*C.JumpHBoost;s.hold=C.JumpHold;s.g=false}
  else{const d=at(1)?1:at(-1)?-1:0;if(d){s.vx=-d*C.WJump;s.vy=C.JumpSpeed;s.hold=C.JumpHold;s.lock=C.WJForce;s.ld=-d}}}
 const dx=s.lock>0?s.ld:I.x,tg=C.MaxRun*dx;s.lock-=DT;
 const over=dx&&Math.abs(s.vx)>C.MaxRun*Math.abs(dx)&&Math.sign(s.vx)==Math.sign(dx),acc=(over?57.143:C.RunAccel)*(s.g?1:C.AirMult)*DT;
 if(!(s.lock>0))s.vx=Math.abs(tg-s.vx)<=acc?tg:s.vx+Math.sign(tg-s.vx)*acc;
 if(!s.g){const sl=I.x&&at(Math.sign(I.x))&&s.vy<=0,mf=sl?C.SlideMax:C.MaxFall;s.vy=Math.max(-mf,s.vy-C.Gravity*(I.j&&Math.abs(s.vy)<C.HalfGrav?.5:1)*DT);
  if(s.hold>0){if(I.j){s.vy=Math.max(s.vy,C.JumpSpeed);s.hold-=DT}else s.hold=0}}
 s.x+=s.vx*DT;let r=hit(s.x,s.y);if(r){s.x=s.vx>0?r.x-.5:r.x+r.w+.5;s.vx=0}
 s.y+=s.vy*DT;r=hit(s.x,s.y);if(r){if(s.vy<=0)s.y=r.y+r.h;else s.y=r.y-1;s.vy=0;s.hold=0}
 s.g=s.vy<=0&&!!hit(s.x,s.y-.03);if(s.g)s.vy=0;
 s.t+=DT;s.f++;s.hitting=false;
 for(const k of w.spikes||[])if(touch(k,s.x,s.y,s.t)){s.hitting=true;s.grazed=true;
  const a=offs(k,s.t-DT),b=offs(k,s.t),n=N[k.f],out=((s.x-px-b[0]+a[0])*n[0]+(s.y-py-b[1]+a[1])*n[1])/DT;
  if(rule=='eski'||out<=AWAY)s.dead=true}
 for(const b of w.balls||[]){const o=offs(b,s.t),bx=b.x+o[0],by=b.y+o[1],qx=Math.max(s.x-.5,Math.min(s.x+.5,bx)),qy=Math.max(s.y,Math.min(s.y+1,by));if(Math.hypot(qx-bx,qy-by)<b.r)s.dead=true}
 return s}
function run(w,rule){const s=start(w),tr=[];for(let i=0;i<w.frames;i++){step(w,s,w.in(i,s),rule);tr.push({...s});}return tr}
if(typeof module!='undefined')module.exports={step,start,run,touch,C,DT,hiAt};
