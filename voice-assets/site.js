'use strict';
const $ = selector => document.querySelector(selector);
const links = Array.from(document.querySelectorAll('nav a'));
function locate(){
  const current = links.filter(a=>$(a.hash).getBoundingClientRect().top<window.innerHeight*.35).pop() || links[0];
  for(const a of links){
    if(a===current) a.setAttribute('aria-current','location');
    else a.removeAttribute('aria-current');
  }
}
addEventListener('scroll',locate,{passive:true});
locate();
$('.command button').onclick=async function(){
  try{
    await navigator.clipboard.writeText($('.command code').textContent);
    this.textContent='Đã chép';
  }catch{
    const r=document.createRange();
    r.selectNodeContents($('.command code'));
    getSelection().removeAllRanges();
    getSelection().addRange(r);
    this.textContent='Ctrl + C';
  }
  setTimeout(()=>this.textContent='Sao chép',2200);
};

// Parametric ribbons with varying phase, drawn in device pixels.
const canvas=$('canvas'), g=canvas.getContext('2d');
const motion=matchMedia('(prefers-reduced-motion: reduce)');
let phase=0,level=0;
function draw(){
  const w=canvas.clientWidth,h=canvas.clientHeight,d=Math.min(devicePixelRatio,2);
  if(!w||!h)return;
  if(canvas.width!==Math.round(w*d)||canvas.height!==Math.round(h*d)){
    canvas.width=Math.round(w*d);canvas.height=Math.round(h*d);
  }
  g.setTransform(w*d/760,0,0,h*d/360,0,0);
  g.clearRect(0,0,760,360);
  const grad=g.createLinearGradient(0,0,760,0);
  ['#62c7ff00','#24bdf3','#2865f7','#4a35f6','#8845ef','#bd68f4','#c958ea00'].forEach((c,i)=>grad.addColorStop(i/6,c));
  g.strokeStyle=grad;
  for(let j=0;j<92;j++){
    const a=j/91;
    g.globalAlpha=.33+.42*Math.pow(Math.cos(a*Math.PI*3),4);
    g.lineWidth=j%9===0?1.7:.88;
    g.beginPath();
    for(let x=0;x<=760;x+=3){
      const t=x/760, u=t*Math.PI, z=Math.sin(u);
      const y=178+z*(1+level*.16)*(98*Math.sin(6*u-3.6*a+phase)*Math.sin(u+a*2-1)
        +49*Math.cos(9*u+a*4+phase*.65)*z +33*Math.sin(3*u+a*5+phase));
      g.lineTo(x,y);
    }
    g.stroke();
  }
}
new ResizeObserver(draw).observe(canvas);
draw();

const rec=$('#play'),listen=$('#listen'),save=$('#save'),note=$('#note'),audio=$('audio'),seek=$('#seek'),time=$('output');
let recorder,stream,ctx,analyser,data,url,started,timeout,frame;
function animate(now){
  if(!motion.matches){
    phase=now*.002;
    if(stream && analyser){
      analyser.getByteTimeDomainData(data);
      level=Math.min(1,Math.max(...data)/32-4);
    }
    draw();
  }
  if(stream) progress((now-started)/1000,30);
  frame=requestAnimationFrame(animate);
}
function reset(){
  cancelAnimationFrame(frame);phase=level=0;draw();
}
function progress(sec,max){
  time.textContent='0:'+String(Math.floor(Math.min(30,sec))).padStart(2,'0');
  seek.value=max?Math.min(1000,sec/max*1000):0;
  seek.style.setProperty('--p',seek.value/10+'%');
}
function release(){
  clearTimeout(timeout);
  stream?.getTracks().forEach(t=>t.stop());
  stream=null;reset();
  rec.classList.remove('recording');
  rec.innerHTML='<svg><use href="#mic"/></svg>';
  rec.setAttribute('aria-label','Bắt đầu ghi âm');
}
// Mono PCM16 RIFF for the desktop STT engine.
function wav(pcm){
  const buf=new ArrayBuffer(44+pcm.length*2),v=new DataView(buf);
  const str=(p,s)=>[...s].forEach((c,i)=>v.setUint8(p+i,c.charCodeAt(0)));
  const u32=(p,n)=>v.setUint32(p,n,true),u16=(p,n)=>v.setUint16(p,n,true);
  str(0,'RIFF');u32(4,buf.byteLength-8);str(8,'WAVEfmt ');u32(16,16);
  u16(20,1);u16(22,1);u32(24,16000);u32(28,32000);u16(32,2);u16(34,16);
  str(36,'data');u32(40,pcm.length*2);
  pcm.forEach((n,i)=>v.setInt16(44+2*i,Math.round(Math.min(1,Math.max(-1,n))*32767),true));
  return new Blob([buf],{type:'audio/wav'});
}
rec.onclick=async()=>{
  if(stream){if(recorder?.state==='recording')recorder.stop();return;}
  if(!navigator.mediaDevices?.getUserMedia || !window.MediaRecorder || !window.AudioContext){
    note.textContent='Cần trình duyệt hỗ trợ ghi âm và kết nối HTTPS. Bạn vẫn có thể ghi trực tiếp trong Studio.';return;
  }
  audio.pause();rec.disabled=true;
  note.textContent='Hãy cho phép truy cập micro để bắt đầu.';
  try{
    ctx=new AudioContext();
    await ctx.resume();
    stream=await navigator.mediaDevices.getUserMedia({audio:true});
    analyser=ctx.createAnalyser();analyser.fftSize=256;
    ctx.createMediaStreamSource(stream).connect(analyser);
    data=new Uint8Array(256);
    const chunks=[];
    recorder=new MediaRecorder(stream);
    recorder.ondataavailable=e=>chunks.push(e.data);
    recorder.onstop=async()=>{
      rec.disabled=true;release();
      try{
        const raw=await ctx.decodeAudioData(await new Blob(chunks).arrayBuffer());
        const offline=new OfflineAudioContext(1,Math.min(480000,Math.ceil(raw.duration*16000)),16000);
        const src=offline.createBufferSource();
        src.buffer=raw;src.connect(offline.destination);src.start();
        const output=await offline.startRendering();
        if(url)URL.revokeObjectURL(url);
        url=URL.createObjectURL(wav(output.getChannelData(0)));
        audio.src=save.href=url;
        listen.hidden=save.hidden=seek.disabled=false;
        progress(0,1);
        note.textContent='Nghe lại hoặc tải WAV. Ghi lần nữa sẽ thay bản hiện tại.';
      }catch{note.textContent='Không đọc được âm thanh. Hãy thử ghi lâu hơn.';}
      finally{await ctx.close();rec.disabled=false;}
    };
    recorder.start();started=performance.now();
    rec.disabled=false;rec.classList.add('recording');
    rec.innerHTML='■';rec.setAttribute('aria-label','Dừng ghi âm');
    listen.hidden=save.hidden=seek.disabled=true;
    note.textContent='Đang ghi trên máy. Nhấn nút vuông để dừng.';
    timeout=setTimeout(()=>{if(recorder.state==='recording')recorder.stop()},30000);
    animate(started);
  }catch{
    release();ctx?.close();rec.disabled=false;
    note.textContent='Chưa dùng được micro. Kiểm tra thiết bị và quyền ghi âm của trình duyệt.';
  }
};
listen.onclick=()=>audio.paused?audio.play().catch(()=>note.textContent='Không thể phát. Hãy tải WAV để nghe.'):audio.pause();
audio.onplay=()=>{listen.textContent='Ⅱ';listen.setAttribute('aria-label','Tạm dừng');animate(performance.now())};
audio.onpause=()=>{listen.textContent='▶';listen.setAttribute('aria-label','Nghe lại');reset()};
audio.ontimeupdate=()=>{if(!stream)progress(audio.currentTime,audio.duration)};
seek.oninput=()=>{if(audio.duration)audio.currentTime=audio.duration*seek.value/1000};
addEventListener('pagehide',()=>{audio.pause();release()});
