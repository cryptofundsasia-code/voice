type State = {voices:string[], message:string, recording:boolean, hasAudio:boolean,
  take:null|{text:string,voice:string,source:string}}
declare const chrome:{webview:{
  postMessage:(q:{op:string,text:string,voice:string})=>void,
  addEventListener:(event:string,f:(e:{data:State})=>void)=>void
}}
const el=(id:string)=>document.getElementById(id)!
const editor=el('text') as HTMLTextAreaElement
const voice=el('voice') as HTMLSelectElement
const buttons=Array.from(document.querySelectorAll('button'))
let recording=false, audio=false, busy=true
function render(){
  el('count').textContent=editor.value.length.toLocaleString('vi-VN')+' / 3.000 ký tự'
  editor.readOnly=voice.disabled=busy||recording
  for(const b of buttons){
    b.disabled=busy || (recording && b.id!=='record') ||
      (['save','export','play'].includes(b.id)&&!audio) ||
      (b.id==='tts' && (!editor.value.trim()||editor.value.length>3000))
  }
  el('record').textContent=recording?'■  Dừng và chép lời':'●  Ghi âm'
  el('record').classList.toggle('live',recording)
}
function send(op:string){
  busy=true
  el('status').textContent=op==='tts'?'Đang tổng hợp trên CPU…':'Đang xử lý…'
  render()
  chrome.webview.postMessage({op,text:editor.value,voice:voice.value})
}
chrome.webview.addEventListener('message',({data:s})=>{
  busy=false
  recording=s.recording
  audio=s.hasAudio
  if(!voice.length){
    for(const name of s.voices)voice.add(new Option(name,name))
    if(s.voices.includes('Hải Đăng'))voice.value='Hải Đăng'
  }
  if(s.take){
    editor.value=s.take.text
    if(!s.voices.includes(s.take.voice))voice.add(new Option(s.take.voice+' (chưa cài)',s.take.voice))
    voice.value=s.take.voice
  }
  el('status').textContent=s.message
  render()
})
editor.oninput=voice.onchange=()=>{render();if(audio)el('status').textContent='Nghe và xuất WAV sử dụng bản trước khi chỉnh sửa.'}
for(const b of buttons)b.onclick=()=>send(recording?'stop':b.id)
send('ready')
