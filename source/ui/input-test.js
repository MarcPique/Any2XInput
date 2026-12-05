// The input view consumes a latest-value channel; metadata never drives its animation.
window.AnyInputTest=(()=>{
    const q=s=>document.querySelector(s),neutral=()=>({buttons:0,lx:0,ly:0,rx:0,ry:0,lt:0,rt:0});
    const bits={A:4096,B:8192,X:16384,Y:32768,LB:256,RB:512,Back:32,Start:16,Guide:1024,L3:64,R3:128,Up:1,Down:2,Left:4,Right:8};
    let api=null,key='',signature='',watch='',pending=false,latest=null,lastRawAt=0,mode='input',lastSequence=-1;
    const frames=new Map(),stats={received:0,painted:0,started:0,lastPaint:0,maxPending:0,ages:[]};
    function text(el,value){if(el&&el.textContent!==value)el.textContent=value;}
    function notifyView(){if(!api)return;const page=api.page(),raw=q('#input .raw-details')?.open??false;const sig=JSON.stringify([page,key,raw]);if(sig===watch)return;watch=sig;api.send('view',{page,key,raw});}
    function sync(state,preferred){
        const select=q('#testDevice'),list=state.devices.map(d=>[d.key,d.name]),sig=JSON.stringify(list);
        if(sig!==signature){select.replaceChildren(...list.map(([value,name])=>{const o=document.createElement('option');o.value=value;o.textContent=name;return o}));signature=sig;}
        if(!state.devices.some(d=>d.key===key))key=state.devices.find(d=>d.key===preferred)?.key||state.devices[0]?.key||'';
        if(select.value!==key)select.value=key;notifyView();
        if(!frames.has(key)){const d=state.devices.find(d=>d.key===key);queue({key,sequence:-1,sentAt:Date.now(),live:d?.live??false,input:d?.input||neutral(),output:d?.output||neutral(),status:d?.status||'Sin mando',outputName:d?.outputName||'—',name:d?.name||'',raw:d?.raw});}
    }
    function queue(frame){latest=frame;if(pending)return;pending=true;stats.maxPending=Math.max(stats.maxPending,1);requestAnimationFrame(paint);}
    function thumb(id,x,y){const cap=q('#stick'+id+' .stick-thumb');const transform=`translate3d(${x*39}px,${-y*39}px,0)`;if(cap.style.transform!==transform)cap.style.transform=transform;text(q('#values'+id),`X ${x.toFixed(2)} · Y ${y.toFixed(2)}`);}
    function paint(){
        pending=false;const f=latest;if(!f||f.key!==key||api?.page()!=='input')return;
        const p=f.live?(f[mode]||neutral()):neutral();thumb('L',p.lx,p.ly);thumb('R',p.rx,p.ry);
        for(const [id,v] of [['L',p.lt],['R',p.rt]]){q('#trigger'+id).style.width=(v*100)+'%';text(q('#trigger'+id+'Value'),Math.round(v*100)+'%');}
        for(const [name,bit] of Object.entries(bits))q(`[data-live="${name}"]`)?.classList.toggle('pressed',(p.buttons&bit)!==0);
        text(q('#liveStatus'),`${f.name?f.name+' · ':''}${I18n.text(mode==='input'?'Entrada del mando':'Salida del perfil')} · ${I18n.text(f.status)}`);
        if(f.raw&&q('#input .raw-details')?.open&&performance.now()-lastRawAt>120){lastRawAt=performance.now();const r=f.raw;text(q('#rawInput'),[f.name,I18n.text('Ejes')+': '+r.axes.map((v,i)=>`a${i} ${v.toFixed(3)}`).join('   '),I18n.text('Botones')+': '+r.buttons.map((v,i)=>v?'b'+i:'').filter(Boolean).join(' '),I18n.text('Cruceta')+': '+r.hats.join(', '),I18n.text('Acelerómetro')+': '+r.accel.map(v=>v.toFixed(3)).join(' / '),I18n.text('Giroscopio')+': '+r.gyro.map(v=>v.toFixed(3)).join(' / ')].join('\n'));}
        if(f.sequence>=0&&f.sequence!==lastSequence){lastSequence=f.sequence;stats.painted++;stats.lastPaint=performance.now();stats.ages.push(Math.max(0,Date.now()-f.sentAt));if(stats.ages.length>180)stats.ages.shift();api?.send('inputAck',{sequence:f.sequence});}
    }
    function update(frame){
        stats.received++;if(!stats.started)stats.started=performance.now();
        if(frame.key!==key){api?.send('inputAck',{sequence:frame.sequence});return;}
        frames.set(frame.key,frame);queue(frame);
    }
    function bind(options){
        api=options;q('#testDevice').onchange=e=>{key=e.target.value;latest=null;watch='';notifyView();};
        q('#inputMode').onchange=e=>{mode=e.target.value;const f=frames.get(key);if(f)queue(f);};
        q('#input .raw-details').addEventListener('toggle',notifyView);
        notifyView();
    }
    function enter(preferred){if(preferred&&key!==preferred){key=preferred;latest=null;watch='';}notifyView();}
    function viewChanged(){notifyView();}
    function resetStats(){stats.received=0;stats.painted=0;stats.started=performance.now();stats.lastPaint=0;stats.maxPending=0;stats.ages=[];}
    return {bind,sync,update,enter,viewChanged,resetStats,stats,get key(){return key},get mode(){return mode}};
})();
