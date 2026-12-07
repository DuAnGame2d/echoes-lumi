// Usage: node tools/export_lumi.mjs /path/to/pixelfx-main (run from the Unity project).
import {readFileSync,writeFileSync} from 'node:fs';
import {resolve,join} from 'node:path';
import {pathToFileURL} from 'node:url';
const {loadEffect,renderFrames,spriteSheet}=await import(pathToFileURL(join(resolve(process.argv[2]),'tools/lib/fxlib.mjs')));
const out='Assets/Resources/MageFX',catalog=JSON.parse(readFileSync(out+'/catalog.json'));
const green=['#0b2227','#124138','#16634a','#249263','#42bf80','#78eaa4','#adffd0','#ddffea','#ffffff'];
// Source interval, output rate, gameplay presentation length and typical world width.
const specs=[
 ['orb','arcane/arcane-orb',0,null,24,null,.64],['bolt','lightning/ball-lightning',0,null,24,null,1],
 ['void','shadow/void-orb',0,null,24,null,.72],['shield','holy/divine-shield',0,2.4,24,2.6,2.7],
 ['pillar','fire/flame-pillar',.3,2.4,30,1.3,2.5],['strike','lightning/lightning-strike',0,1.6,30,1,2.5],
 ['zap','lightning/zap-hit',0,.75,30,.65,1.35],['spark','impacts/hit-spark',0,.45,30,.36,.85],
 ['heal','holy/heal-aoe',0,2.75,30,2.1,2.8],['sun','holy/sunburst',0,2.4,30,1.8,16]];
for(const [key,id,begin,end,fps,seconds,worldWidth] of specs){
 const fx=await loadEffect(id);
 const duration=seconds??fx.meta.duration;
 const count=Math.max(2,Math.round(duration*fps));
 const srcFps=Math.max(fps,Math.ceil(count/((end??fx.meta.duration)-begin)));
 const src=renderFrames(fx,{fps:srcFps,actor:false,bg:'none',options:{palette:green,sparks:green,stone:'#465c54'}});
 const picked=Array.from({length:count},(_,i)=>src.frames[Math.min(src.n-1,Math.round(srcFps*(begin+i/count*((end??fx.meta.duration)-begin))))]);
 let l=src.w,t=src.h,r=0,b=0;
 for(const f of picked)for(let y=0;y<src.h;y++)for(let x=0;x<src.w;x++){
  const a=f.clear[(y*src.w+x)*4+3];if(a<4)continue;
  l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);
 }
 const w0=r-l+1,h0=b-t+1,scale=Math.min(1,worldWidth*64/w0);
 const w=Math.max(2,Math.round(w0*scale)),h=Math.max(2,Math.round(h0*scale));
 const frames=picked.map(f=>{
  const clear=new Uint8ClampedArray(w*h*4);
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
   const i=4*((t+Math.floor(y*h0/h))*src.w+l+Math.floor(x*w0/w)),j=4*(y*w+x);
   // Harmonize secondary spark and soot options that bypass the effect palette.
   const peak=Math.max(f.clear[i],f.clear[i+1],f.clear[i+2]),low=Math.min(f.clear[i],f.clear[i+1],f.clear[i+2]);
   clear[j]=Math.round(low+.17*(peak-low));clear[j+1]=peak;clear[j+2]=Math.round(low+.55*(peak-low));clear[j+3]=f.clear[i+3];
  }
  return {clear};
 });
 const name='lumi-'+key, sheet=spriteSheet(fx,{w,h,n:count,fps,frames},name);
 writeFileSync(out+'/'+name+'.png',sheet.png);
 catalog.entries=catalog.entries.filter(e=>e.name!==name);
 catalog.entries.push({name,width:w,height:h,columns:sheet.json.meta.pixelfx.columns,count,pivotX:['pillar','strike'].includes(key)?(fx.meta.origin[0]-l)/w0:.5,pivotY:['pillar','strike'].includes(key)?1-(fx.meta.origin[1]-t)/h0:.5,visibleWidth:w,fps});
 console.log(name,count,fps,w,h);
}
writeFileSync(out+'/catalog.json',JSON.stringify(catalog,null,2));
