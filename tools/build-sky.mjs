import { readFileSync, writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
const file = name => fileURLToPath(new URL('../'+name,import.meta.url));
const base64 = name => readFileSync(file('media/'+name+'.webp')).toString('base64');
let seed=722;
const next = () => (seed = Math.imul(seed,1664525)+1013904223>>>0)/4294967296;
const stars=Array.from({length:3},(_,p)=>{
  let group='<g class="s'+(p+1)+'" color="'+['#ffe3ab','#ffeffd','#adcfff'][p]+'">';
  for(let i=0;i<32;i++){
    const x=Math.round(1800*next()), y=Math.round(540*next()), r=(next()*.6+.25).toFixed(2);
    if(x>692&&x<1120)continue;
    group+=i%4===0?'<use xlink:href="#spark" transform="translate('+x+' '+y+') scale('+r+')"/>':'<circle cx="'+x+'" cy="'+y+'" r="'+(r*1.9).toFixed(2)+'" fill="currentColor"/>';
  }
  return group+'</g>';
}).join('\n    ');
const svg=readFileSync(file('design/sky.template.svg'),'utf8').replaceAll('\r\n','\n').replace('@@SKY@@',base64('orbit')).replace('@@GIRL@@',base64('nova')).replace('@@STARS@@',stars);
if(Buffer.byteLength(svg)>524288) throw new Error('Home SVG exceeds the Antigravity limit');
writeFileSync(file('antigravity/assets/home.svg'),svg);
console.log('Home wallpaper',Buffer.byteLength(svg),'bytes');
