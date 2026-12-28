// node 22.13+ tests/ui.mjs
import {readFileSync} from 'node:fs'
import {stripTypeScriptTypes} from 'node:module'
import {runInNewContext} from 'node:vm'
import assert from 'node:assert/strict'
const html=readFileSync('ui/index.html','utf8')
const items=Object.fromEntries([...html.matchAll(/<(\w+)[^>]* id="(\w+)"/g)].map(([,tag,id])=>[id,{tag,id,value:'',classList:{toggle(){}},length:0,add(){this.length++}}]))
let receive,request
runInNewContext(stripTypeScriptTypes(readFileSync('ui/app.ts','utf8')),{
  document:{getElementById:id=>items[id],querySelectorAll:t=>Object.values(items).filter(x=>x.tag===t)},
  chrome:{webview:{postMessage:m=>request=m,addEventListener:(_,f)=>receive=f}},
  Option:class{}
})
assert.equal(request.op,'ready')
const state={voices:['Mai Anh','Hải Đăng'],hasAudio:false,recording:false}
receive({data:state})
assert.equal(items.voice.value,'Hải Đăng')
assert(items.tts.disabled)
items.record.onclick()
assert.equal(request.op,'record')
receive({data:{...state,recording:true}})
assert(items.text.readOnly)
items.record.onclick()
assert.equal(request.op,'stop')
receive({data:{...state,hasAudio:true,take:{text:'Tôi ở Bến Tre.',voice:'Mai Anh'}}})
assert(!items.save.disabled)
items.tts.onclick()
assert.equal(request.text,'Tôi ở Bến Tre.')
assert.equal(request.voice,'Mai Anh')
assert.equal(request.op,'tts')
console.log('UI OK')
