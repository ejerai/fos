[prototype.html](https://github.com/user-attachments/files/35652682/prototype.html)
<!DOCTYPE html>
<html lang="id">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<title>FOS – File Optimizer Shortcut (Prototype)</title>
<style>
*{box-sizing:border-box}
html,body{margin:0;height:100%;overflow:hidden;background:#17110f}
body{color:#f3f3f3;font:13px/1.4 "Segoe UI Variable","Segoe UI",system-ui,-apple-system,sans-serif;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none}
button{font:inherit;color:inherit;cursor:pointer;touch-action:manipulation}
svg.ln{width:17px;height:17px;fill:none;stroke:currentColor;stroke-width:1.6;stroke-linecap:round;stroke-linejoin:round;flex:none}
#stage{position:fixed;inset:0;height:100vh;height:100dvh;overflow:hidden}
#wall{position:absolute;inset:0;width:100%;height:100%}

/* desktop */
.dtop{position:absolute;left:6px;top:6px;bottom:54px;display:flex;flex-direction:column;flex-wrap:wrap;align-content:flex-start;gap:6px;width:180px;overflow:hidden}
.di{width:84px;height:86px;padding:4px 2px;display:flex;flex-direction:column;align-items:center;gap:4px;text-align:center;font-size:12px;line-height:1.25;border-radius:4px;text-shadow:0 1px 3px #000}
.di:hover{background:rgba(255,255,255,.1)}.di svg{width:42px;height:44px;flex:none}
.hint{position:absolute;right:12px;top:8px;font-size:12px;color:#d4d4d4;background:#202020;border:1px solid #3a3a3a;border-radius:6px;padding:4px 10px}
.touch{display:none}

/* explorer */
#explorer{position:absolute;left:max(196px,calc(50% - 485px));top:max(40px,calc((100% - 48px - 600px)/2));width:min(970px,calc(100% - 208px));height:min(600px,calc(100% - 96px));display:flex;flex-direction:column;background:#191919;border:1px solid #3d3d3d;border-radius:9px;box-shadow:0 20px 55px rgba(0,0,0,.55);overflow:hidden}
.tb{display:flex;justify-content:space-between;align-items:flex-end;height:41px;padding-left:9px;background:#0e0e0e;flex:none}
.tab{display:flex;align-items:center;gap:9px;width:240px;max-width:60%;height:33px;padding:0 12px;background:#202020;border-radius:7px 7px 0 0}.tab em{margin-left:auto;font-style:normal;color:#bbb}
.ctl{display:flex;align-self:flex-start}.ctl span{width:46px;height:32px;display:grid;place-items:center}
.fold{width:16px;height:13px;border-radius:2px;background:linear-gradient(#f2b92f 0 22%,#ffd96a 22%);flex:none}
.nav{display:flex;gap:16px;align-items:center;padding:7px 14px;background:#202020;border-bottom:1px solid #333;flex:none}
.nav .off{color:#666}
.addr,.srch{height:30px;display:flex;align-items:center;gap:10px;padding:0 12px;border-radius:4px;background:#2c2c2c;white-space:nowrap;overflow:hidden}
.addr{flex:1;min-width:0}.srch{width:200px;color:#aaa;justify-content:space-between}
.cmd{display:flex;gap:20px;align-items:center;padding:0 16px;height:44px;background:#202020;border-bottom:1px solid #333;flex:none;white-space:nowrap;overflow:hidden}
.cmd>span{display:flex;gap:7px;align-items:center}.cmd .end{margin-left:auto}
#multi{display:none;border:1px solid #484848;background:#2c2c2c;border-radius:5px;padding:4px 12px}#multi.on{background:#7c6cff;border-color:#7c6cff}
.bodyx{display:flex;flex:1;min-height:0}
aside{width:172px;flex:none;padding:8px 6px;border-right:1px solid #2e2e2e;overflow:hidden}
aside div{display:flex;gap:9px;align-items:center;height:30px;padding:0 10px;border-radius:4px;white-space:nowrap}
aside div:first-child{background:#2d2d2d;margin-bottom:8px}aside i{width:15px;height:13px;border-radius:3px;background:#f3c13f;flex:none}
.grid{flex:1;min-width:0;padding:10px;display:grid;grid-template-columns:repeat(auto-fill,minmax(100px,1fr));gap:3px 4px;align-content:start;overflow:auto}
.file{display:flex;flex-direction:column;align-items:center;gap:5px;padding:6px 3px;border:1px solid transparent;border-radius:3px;text-align:center;font-size:12px;line-height:1.3;word-break:break-word;min-width:0;cursor:default}
.file:hover{background:#2d2d2d}.file.sel{background:#383838;border-color:#666}.file.new{animation:fl 1.6s}
.file svg{width:88px;height:52px;flex:none}.file svg.tall{height:76px}
.file span{display:-webkit-box;-webkit-line-clamp:3;-webkit-box-orient:vertical;overflow:hidden}
@keyframes fl{0%,40%{background:rgba(124,108,255,.45)}}
.stat{display:flex;gap:14px;padding:5px 14px;border-top:1px solid #2e2e2e;font-size:12px;color:#ccc;flex:none;white-space:nowrap;overflow:hidden}

/* taskbar */
#task{position:absolute;left:0;right:0;bottom:0;height:48px;z-index:7;display:flex;align-items:center;justify-content:space-between;padding:0 10px;background:#1c1c1c;border-top:1px solid #333;font-size:12px}
.tl{width:190px;line-height:1.2}
.tc{position:absolute;left:50%;transform:translateX(-50%);display:flex;gap:5px;align-items:center}
.ti{width:40px;height:40px;border-radius:5px;display:grid;place-items:center;position:relative}.ti:hover{background:#333}
.ti.run::after{content:"";position:absolute;bottom:1px;width:16px;height:3px;border-radius:2px;background:#4a9cf6}
.ti i{width:23px;height:23px;border-radius:6px}
.start{width:20px;height:20px;display:grid;grid-template-columns:1fr 1fr;gap:2px}.start b{background:#3b9cf0;border-radius:1px}
.pill{width:180px;height:34px;margin:0 3px;border-radius:17px;background:#303030;border:1px solid #444;display:flex;align-items:center;gap:9px;padding:0 13px;color:#bbb}
.tr{display:flex;align-items:center;justify-content:flex-end;gap:2px;margin-left:auto}
.tr button{border:0;background:transparent;border-radius:5px;padding:7px 6px;display:flex}.tr button:hover{background:#333}
.sys{display:flex;gap:8px;padding:0 6px}#clk{text-align:right;line-height:1.25;white-space:nowrap}
#flyout{position:absolute;right:110px;bottom:56px;z-index:7;display:none;padding:8px;border-radius:8px;background:#2b2b2b;border:1px solid #444;box-shadow:0 8px 28px rgba(0,0,0,.45)}
#flyout.on{display:flex;gap:4px}
#flyout button{width:44px;height:44px;border:0;background:transparent;border-radius:5px;display:grid;place-items:center}#flyout button:hover{background:#3d3d3d}

/* menu radial FOS: datar, tanpa efek kaca */
.ring{position:absolute;width:0;height:0;z-index:8}
.disc{position:absolute;left:-150px;top:-150px;width:300px;height:300px;border-radius:50%;background:rgba(22,22,28,.8);border:1px solid #5c5c64;animation:pop .14s ease-out}
.hub,.it{position:absolute;border-radius:50%;display:grid;place-items:center;text-align:center;font-weight:700;animation:pop .16s ease-out}
.hub{left:-39px;top:-39px;width:78px;height:78px;background:#7c6cff;color:#fff;font-size:17px}
.it{width:76px;height:76px;margin:-38px 0 0 -38px;padding:4px;background:#2b2c35;border:1.5px solid #7c6cff;color:#fff;font-size:12px;transition:background .12s,transform .12s}
.it:hover,.it:focus-visible{background:#7c6cff;transform:scale(1.07);outline:0}
@keyframes pop{from{opacity:0;transform:scale(.75)}}
.deny{position:absolute;z-index:9;padding:6px 12px;border-radius:6px;background:#2b2b2b;border:1px solid #484848;font-size:12px;transform:translate(-50%,-130%);white-space:nowrap;pointer-events:none}

/* notifikasi & pengaturan */
.wt{position:absolute;right:10px;bottom:58px;z-index:9;width:min(330px,calc(100% - 20px));padding:11px 14px 14px;border-radius:8px;background:#2b2b2b;border:1px solid #444;box-shadow:0 10px 36px rgba(0,0,0,.5);animation:in .3s ease-out}
@keyframes in{from{transform:translateX(110%)}}
.wh{display:flex;justify-content:space-between;align-items:center;color:#bbb;font-size:12px}.wh button{border:0;background:transparent;padding:2px 6px}
.wt b{display:block;margin:6px 0 1px;font-size:13.5px}.wt p{margin:0;color:#ddd;overflow-wrap:anywhere}
#settings{position:absolute;left:50%;top:calc(50% - 24px);transform:translate(-50%,-50%);z-index:8;display:none;width:min(400px,calc(100% - 16px));max-height:calc(100% - 64px);overflow:auto;padding:16px 18px;border-radius:9px;background:#202020;border:1px solid #444;box-shadow:0 20px 55px rgba(0,0,0,.6)}
#settings h2{margin:0 0 2px;font-size:20px}#settings p{margin:0 0 12px;color:#aaa}
.head{display:flex;justify-content:space-between;align-items:flex-start}.head button{border:0;background:transparent;padding:4px 8px}
.seg{display:grid;grid-template-columns:repeat(3,1fr);gap:4px;margin-bottom:10px}
.btn,.seg button{border:1px solid #484848;background:#2d2d2d;border-radius:5px;padding:7px 12px}
.seg button.on,.btn.pri{background:#7c6cff;border-color:#7c6cff}.btn:disabled{opacity:.45;cursor:default}
input[type=range]{width:100%;accent-color:#7c6cff}.big{font-size:26px;font-weight:700;margin:4px 0 12px}
.foot{display:flex;justify-content:flex-end;gap:8px}

/* responsive */
@media(max-width:900px){
  .dtop,.tl{display:none}
  #explorer{left:8px;top:40px;width:calc(100% - 16px);height:calc(100% - 96px)}
  .tc{position:static;transform:none}.pill{width:44px;padding:0;justify-content:center}.pill span{display:none}
}
@media(max-width:640px){
  aside,.srch,.cmd .opt,.nav .opt,.sys,.tc .opt{display:none}
  .nav{gap:12px;padding:7px 10px}.cmd{gap:14px;padding:0 10px}.cmd .lb{display:none}
  .grid{grid-template-columns:repeat(auto-fill,minmax(88px,1fr));padding:6px}.file svg{width:74px}
  .ctl span{width:34px}
}
@media(pointer:coarse){#multi{display:block}.mouse{display:none}.touch{display:inline}}
@media(max-height:480px){#explorer{top:6px;height:calc(100% - 60px)}.hint{display:none}.nav{display:none}}
</style>
</head>
<body>
<div id="stage">
  <svg id="wall" viewBox="0 0 1600 900" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
    <defs>
      <radialGradient id="bg" cx="50%" cy="38%" r="75%"><stop offset="0" stop-color="#3a261c"/><stop offset="1" stop-color="#120d0c"/></radialGradient>
      <linearGradient id="g1" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#d49a4c"/><stop offset="1" stop-color="#3b1d10"/></linearGradient>
      <linearGradient id="g2" x1="1" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#8d3b30"/><stop offset="1" stop-color="#1c0c0b"/></linearGradient>
    </defs>
    <rect width="1600" height="900" fill="url(#bg)"/>
    <path d="M150 900C190 620 330 470 640 420C520 560 500 720 620 900Z" fill="url(#g1)" opacity=".75"/>
    <path d="M360 900C470 640 760 560 1060 650C1230 700 1330 790 1390 900Z" fill="url(#g2)" opacity=".85"/>
    <path d="M980 900C1180 700 1180 460 1010 250C1380 330 1500 640 1320 900Z" fill="url(#g1)" opacity=".5"/>
  </svg>

  <div class="dtop" id="dtop"></div>
  <div class="hint"><span class="mouse">Alt + klik file</span><span class="touch">Tahan file untuk menu FOS</span></div>

  <section id="explorer">
    <div class="tb"><div class="tab"><i class="fold"></i>fos testing<em>✕</em></div><div class="ctl"><span>—</span><span>▢</span><span>✕</span></div></div>
    <div class="nav"><span class="off">←</span><span class="off opt">→</span><span>↑</span><span class="opt">⟳</span><div class="addr">ezra - Personal&ensp;›&ensp;Desktop&ensp;›&ensp;fos testing</div><div class="srch">Search fos testing <span>⌕</span></div></div>
    <div class="cmd"><span>⊕ <span class="lb">New</span></span><span class="opt">✂</span><span>⧉</span><span class="opt">✎</span><span class="opt">↗</span><span>🗑</span><span>⇅ <span class="lb">Sort ⌄</span></span><span>▢ <span class="lb">View ⌄</span></span><span class="opt">•••</span><button id="multi" class="end">Pilih banyak</button></div>
    <div class="bodyx"><aside id="side"></aside><div class="grid" id="grid"></div></div>
    <div class="stat" id="stat"></div>
  </section>

  <section id="settings">
    <div class="head"><div><h2>Pengaturan FOS</h2><p>Atur seberapa kuat file dikompres.</p></div><button id="x">✕</button></div>
    <div class="seg" id="seg"><button data-v="25">Ringan 25%</button><button data-v="50">Seimbang 50%</button><button data-v="75">Kuat 75%</button></div>
    <input type="range" id="rng" min="10" max="90">
    <div class="big" id="val"></div>
    <div class="foot"><button class="btn" id="cancel">Batal</button><button class="btn pri" id="save">Simpan</button></div>
  </section>

  <div id="flyout"><button id="fosico" title="Pengaturan FOS"><svg class="ln" viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="14" rx="2.5"/><path d="M9 5v14"/></svg></button></div>
  <div id="task">
    <div class="tl"><b>84°F</b><br>Berawan</div>
    <div class="tc">
      <div class="ti"><div class="start"><b></b><b></b><b></b><b></b></div></div>
      <div class="pill"><svg class="ln" viewBox="0 0 24 24"><circle cx="11" cy="11" r="7"/><path d="M20 20l-4-4"/></svg><span>Search</span></div>
      <div class="ti run"><i class="fold" style="width:24px;height:19px"></i></div>
      <div class="ti run"><i style="background:#e8a33d;border-radius:50%"></i></div>
      <div class="ti run opt"><i style="background:#1db954;border-radius:50%"></i></div>
      <div class="ti run opt"><i style="background:#2f80ed"></i></div>
    </div>
    <div class="tr">
      <button id="chev" title="Ikon tersembunyi"><svg class="ln" viewBox="0 0 24 24"><path d="M6 15l6-6 6 6"/></svg></button>
      <span class="sys"><svg class="ln" viewBox="0 0 24 24"><path d="M2 9a15 15 0 0120 0M5 13a10 10 0 0114 0M8.5 16.5a5 5 0 017 0"/></svg><svg class="ln" viewBox="0 0 24 24"><path d="M4 9h4l5-4v14l-5-4H4zM17 9a4 4 0 010 6"/></svg><svg class="ln" viewBox="0 0 24 24"><rect x="2" y="8" width="17" height="9" rx="2"/><path d="M22 11v3"/></svg></span>
      <span id="clk"></span>
    </div>
  </div>
</div>

<script>
const $ = s => document.querySelector(s);
const stage = $('#stage'), grid = $('#grid');

/* ikon & thumbnail (digambar sendiri) */
const svg = (vb, body, cls='') => `<svg class="${cls}" viewBox="${vb}">${body}</svg>`;
const page = '<path d="M14 3h40l16 16v68H14z" fill="#f4f4f5"/><path d="M54 3v16h16z" fill="#c9c9cf"/>';
const ICON = {
  pdf: svg('0 0 84 90', page+'<rect x="22" y="44" width="40" height="22" rx="3" fill="#dc2626"/><text x="42" y="60" font-size="14" font-weight="700" fill="#fff" text-anchor="middle">PDF</text>','tall'),
  docx: svg('0 0 84 90', page+'<path d="M32 32h28M32 43h28M32 54h28" stroke="#60a5fa" stroke-width="5"/><rect x="5" y="45" width="34" height="34" rx="6" fill="#2563c9"/><text x="22" y="70" font-size="23" font-weight="700" fill="#fff" text-anchor="middle">W</text>','tall'),
  blank: svg('0 0 84 90', page,'tall'),
  folder: svg('0 0 42 44','<path d="M3 9h14l4 4h18v26H3z" fill="#e3a82b"/><path d="M3 17h36v22H3z" fill="#ffd566"/>'),
  bin: svg('0 0 42 44','<path d="M9 11h24l-3 30H12z" fill="#dbeafe"/><rect x="7" y="6" width="28" height="5" rx="2" fill="#93c5fd"/><path d="M16 18v16M21 18v16M26 18v16" stroke="#3b82f6" stroke-width="2"/>')
};
const scene = (a,b,c,d) => `<rect width="88" height="52" fill="${a}"/><circle cx="${d}" cy="15" r="7" fill="${c}"/><path d="M0 40L24 20l18 16 18-22 28 26v12H0z" fill="${b}"/>`;
const card = '<rect width="88" height="52" fill="#6d63d8"/><rect x="24" y="12" width="40" height="27" rx="3" fill="#fff"/><path d="M30 20h28M30 26h20" stroke="#a5a3c4" stroke-width="2.5"/><rect x="30" y="31" width="18" height="5" rx="2" fill="#6d63d8"/>';
const panel = '<rect width="88" height="52" fill="#0f3f5c"/><rect x="18" y="6" width="52" height="40" rx="2" fill="#262a31"/><path d="M24 14h28M24 22h28M24 30h28M24 38h28" stroke="#6b7280" stroke-width="2.5"/><path d="M58 14h7M58 22h7M58 30h7M58 38h7" stroke="#38bdf8" stroke-width="3.5"/>';
const code = '<rect width="88" height="52" fill="#1e1f22"/><rect width="18" height="52" fill="#2b2d31"/><path d="M24 9h30M30 16h38M30 23h22M24 30h44M30 37h30M24 44h18" stroke="#7dd3a8" stroke-width="2" opacity=".75"/>';
const label = (bg,fg) => `<rect y="7" width="88" height="38" fill="${bg}"/><text x="44" y="33" font-size="20" font-weight="800" font-style="italic" fill="${fg}" text-anchor="middle">TES</text>`;
const ART = [scene('#f2c078','#7a3e2b','#fff3c4',66),scene('#fdf0c8','#e07a2f','#fff',20),scene('#8a6f78','#4a3340','#ffb347',30),scene('#2f8f83','#14453d','#c7f9cc',68),
  scene('#2478a8','#0c3b5e','#e0f2fe',22),panel,panel,scene('#34307a','#18164a','#fca5a5',64),scene('#1b2466','#0b1030','#fde68a',44),scene('#1789b5','#0b4d6e','#bae6fd',70)];

/* data file */
let nextId = 1;
const mk = (n,t,s,art) => ({id:nextId++, n, t, s, art});
let files = [
  ...[312,356,247,298,184,142,138,226,264,418].map((s,i) => mk(`testing ${i+1}.jpg`,'jpg',s,ART[i])),
  mk('testing 11.jpg','jpg',91.6,ART[9]),
  mk('testing 12.png','png',196,code), mk('testing 13.png','png',428,card), mk('testing 14.png','png',512,card), mk('testing 15.png','png',497,card),
  mk('testing 16.pdf','pdf',684),
  mk('testing 17.jpg','jpg',128,label('#fff','#1e3a8a')), mk('testing 18.png','png',134,label('#222','#3b5bdb')), mk('testing 19.webp','webp',112),
  mk('testing 20.docx','docx',2498)
];
const IMG = ['jpg','png','webp'];
const NAME = {jpg:'JPG',png:'PNG',webp:'WebP',pdf:'PDF',docx:'Word'};
const CAP = {jpg:88,png:30,webp:45,docx:85,pdf:80};
const RATIO = {jpg:.8,png:2.4,webp:.55,pdf:.95,docx:.8};
let sel = new Set(), target = 50, draft = 50, ring = null, anchor = null, multi = false, held = false;

const thumb = f => IMG.includes(f.t) ? (f.art ? svg('0 0 88 52', f.art) : ICON.blank) : ICON[f.t];
const fmt = k => k >= 1024 ? (k/1024).toFixed(2)+' MB' : (k < 100 ? k.toFixed(1) : Math.round(k))+' KB';
const picked = () => files.filter(f => sel.has(f.id));

function render(fresh = new Set()){
  grid.innerHTML = files.map(f => `<div class="file${fresh.has(f.id)?' new':''}" data-id="${f.id}" title="${f.n}">${thumb(f)}<span>${f.n}</span></div>`).join('');
  mark();
}
/* hanya ganti class, supaya elemen yang sedang disentuh tidak hilang */
function mark(){
  grid.querySelectorAll('.file').forEach(el => el.classList.toggle('sel', sel.has(+el.dataset.id)));
  const s = picked();
  $('#stat').innerHTML = `<span>${files.length} items</span>` + (s.length ? `<span>${s.length} item${s.length>1?'s':''} selected&ensp;${fmt(s.reduce((a,f) => a+f.s,0))}</span>` : '');
}

/* menu radial */
function actions(list){
  const types = [...new Set(list.map(f => f.t))];
  const kompres = ['compress','Kompres'];
  if(types.every(t => IMG.includes(t))){
    let to = ['png','webp'];
    if(types.length === 1 && types[0] === 'png') to = ['jpg','webp'];
    if(types.length === 1 && types[0] === 'webp') to = ['jpg','png'];
    return [kompres, ...[...to,'pdf'].map(t => [t,'Ke '+NAME[t]])];  /* atas, kanan, bawah, kiri */
  }
  if(types.length === 1 && types[0] === 'pdf') return [kompres, ['docx','Ke Word']];
  return [kompres];
}
function closeRing(){ if(ring){ ring.remove(); ring = null } }
function openRing(x, y){
  closeRing();
  const list = picked(), acts = actions(list), W = stage.clientWidth, H = stage.clientHeight - 48;
  const k = Math.min(1, (W-8)/300, (H-8)/300), R = 150*k+4;
  x = Math.min(Math.max(x,R), W-R); y = Math.min(Math.max(y,R), H-R);
  ring = document.createElement('div'); ring.className = 'ring';
  ring.style.cssText = `left:${x}px;top:${y}px;transform:scale(${k})`;
  ring.innerHTML = `<div class="disc"></div><div class="hub">${list.length > 1 ? list.length+' file' : list[0].t.toUpperCase()}</div>`;
  acts.forEach(([key, text], i) => {
    const a = (-90 + i*360/acts.length) * Math.PI/180, b = document.createElement('button');
    b.className = 'it'; b.textContent = text;
    b.style.left = Math.cos(a)*106+'px'; b.style.top = Math.sin(a)*106+'px';
    b.onclick = e => { e.stopPropagation(); run(key) };
    ring.appendChild(b);
  });
  stage.appendChild(ring);
}
function deny(x, y, msg){
  document.querySelectorAll('.deny').forEach(d => d.remove());
  const d = document.createElement('div'); d.className = 'deny'; d.textContent = msg;
  d.style.left = Math.min(Math.max(x,120), stage.clientWidth-120)+'px'; d.style.top = Math.max(y,40)+'px';
  stage.appendChild(d); setTimeout(() => d.remove(), 1600);
}

/* aksi */
function uniq(n){
  if(!files.some(f => f.n === n)) return n;
  const i = n.lastIndexOf('.'); let c = 2, m;
  while(files.some(f => f.n === (m = n.slice(0,i)+' ('+c+')'+n.slice(i)))) c++;
  return m;
}
function run(key){
  closeRing();
  const src = picked(), made = [];
  const add = (n,t,s,art) => { const f = mk(uniq(n),t,s,art); files.push(f); made.push(f) };
  let before = 0;
  src.forEach(f => {
    const dot = f.n.lastIndexOf('.'), base = f.n.slice(0,dot);
    if(key === 'compress'){
      if(f.s < 100) return;
      const got = Math.min(CAP[f.t], target);
      before += f.s; add(base+'-compressed'+f.n.slice(dot), f.t, f.s*(1-got/100), f.art);
    } else if(f.t !== key){
      before += f.s; add(base+'.'+key, key, f.s*RATIO[key], f.art);
    }
  });
  if(!made.length) return toast('Tidak ada file baru', key === 'compress' ? 'File sudah kecil, tidak perlu dikompres.' : 'File sudah dalam format tersebut.');
  const after = made.reduce((a,f) => a+f.s, 0), size = `${fmt(before)} → ${fmt(after)}`;
  const who = made.length > 1 ? made.length+' file' : made[0].n;
  if(key === 'compress'){
    const p = Math.round(100*(before-after)/before);
    toast('Kompres selesai', `${who} (${size}, hemat ${p}%${target-p > 3 ? ', target '+target+'% tidak tercapai' : ''})`);
  } else toast('Konversi selesai', `${who} (${size})`);
  const ids = new Set(made.map(f => f.id));
  sel = ids; render(ids);
  grid.querySelector(`[data-id="${made[made.length-1].id}"]`).scrollIntoView({block:'nearest', behavior:'smooth'});
}
let timer;
function toast(title, body){
  document.querySelectorAll('.wt').forEach(t => t.remove());
  const t = document.createElement('div'); t.className = 'wt';
  t.innerHTML = '<div class="wh"><span>FOS.App</span><button>✕</button></div><b></b><p></p>';
  t.querySelector('b').textContent = title; t.querySelector('p').textContent = body;
  t.querySelector('button').onclick = () => t.remove();
  stage.appendChild(t); clearTimeout(timer); timer = setTimeout(() => t.remove(), 5500);
}

/* mouse & sentuh */
function openAt(target_, cx, cy){
  const el = target_.closest('.file');
  if(!el) return deny(cx, cy, target_.closest('#explorer') ? 'Alt + klik pada file' : 'FOS hanya bekerja di File Explorer');
  const id = +el.dataset.id;
  if(!sel.has(id)){ sel = multi ? sel.add(id) : new Set([id]); anchor = id }
  mark(); openRing(cx, cy);
}
/* abaikan klik saat jari diangkat setelah tahan lama */
stage.addEventListener('click', e => { if(held){ held = false; e.stopPropagation(); e.preventDefault() } }, true);
stage.addEventListener('click', e => {
  if(!e.target.closest('#flyout,#chev')) $('#flyout').classList.remove('on');
  if(e.target.closest('#settings,#flyout,#chev,.wt,#multi')) return;
  if(e.target.closest('.ring')) return closeRing();
  if(e.altKey){ e.preventDefault(); return openAt(e.target, e.clientX, e.clientY) }
  closeRing();
  const el = e.target.closest('.file');
  if(el){
    const id = +el.dataset.id;
    if(e.shiftKey && anchor){
      const a = files.findIndex(f => f.id === anchor), b = files.findIndex(f => f.id === id);
      sel = new Set(files.slice(Math.min(a,b), Math.max(a,b)+1).map(f => f.id));
    } else {
      if(e.ctrlKey || e.metaKey || multi) sel.has(id) ? sel.delete(id) : sel.add(id);
      else sel = new Set([id]);
      anchor = id;
    }
    mark();
  } else if(e.target.closest('#grid')){ sel.clear(); mark() }
});
stage.addEventListener('contextmenu', e => {
  e.preventDefault(); clearTimeout(press);
  if(held || e.target.closest('.ring,#settings,#task,.wt')) return;
  if(e.pointerType === 'touch') held = true;
  openAt(e.target, e.clientX, e.clientY);
});
let press, start;
stage.addEventListener('pointerdown', e => {
  held = false; clearTimeout(press);
  const el = e.target.closest('.file');
  if(e.pointerType === 'mouse' || !el) return;
  start = [e.clientX, e.clientY];
  press = setTimeout(() => { held = true; openAt(el, ...start) }, 450);
});
stage.addEventListener('pointermove', e => { if(start && Math.hypot(e.clientX-start[0], e.clientY-start[1]) > 10) clearTimeout(press) });
['pointerup','pointercancel'].forEach(n => stage.addEventListener(n, () => clearTimeout(press)));
$('#multi').onclick = () => { multi = !multi; $('#multi').classList.toggle('on', multi); closeRing(); if(!multi){ sel.clear(); mark() } };

document.addEventListener('keydown', e => {
  if(e.key === 'Alt') e.preventDefault();
  if(e.key === 'Escape'){ closeRing(); closeSet() }
  if((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'a'){ e.preventDefault(); sel = new Set(files.map(f => f.id)); mark() }
});
document.addEventListener('keyup', e => { if(e.key === 'Alt') e.preventDefault() });

/* pengaturan */
function sync(){
  $('#rng').value = draft; $('#val').textContent = draft+'%';
  document.querySelectorAll('#seg button').forEach(b => b.classList.toggle('on', +b.dataset.v === draft));
  $('#save').disabled = draft === target;
}
function closeSet(){ $('#settings').style.display = 'none' }
$('#chev').onclick = () => $('#flyout').classList.toggle('on');
$('#fosico').onclick = () => { $('#flyout').classList.remove('on'); closeRing(); draft = target; sync(); $('#settings').style.display = 'block' };
$('#x').onclick = $('#cancel').onclick = closeSet;
$('#rng').oninput = e => { draft = +e.target.value; sync() };
$('#seg').onclick = e => { const b = e.target.closest('button'); if(b){ draft = +b.dataset.v; sync() } };
$('#save').onclick = () => { target = draft; closeSet(); toast('Pengaturan disimpan', 'Target kompresi: '+target+'%.') };

/* isi desktop, sidebar, jam */
$('#dtop').innerHTML = [['bin','Recycle Bin'],['docx','Template Proposa...'],['docx','Permohonan Surat Peng...'],['folder','Google'],['folder','bams sport'],['folder','ja'],['folder','pro'],['folder','za'],['pdf','SURAT PERNYATAA...'],['folder','fos testing']]
  .map(([i,n]) => `<div class="di">${ICON[i]}${n}</div>`).join('');
$('#side').innerHTML = ['ezra - Personal','www','Google','ja','Desktop','Downloads','Documents','Pictures','Music','Videos','Saitama','Screenshots'].map(n => `<div><i></i>${n}</div>`).join('');
function clk(){ const d = new Date(); $('#clk').innerHTML = d.toLocaleTimeString('en-US',{hour:'numeric',minute:'2-digit'})+'<br>'+String(d.getDate()).padStart(2,'0')+'-'+d.toLocaleString('en-US',{month:'short'})+'-'+String(d.getFullYear()).slice(2) }
clk(); setInterval(clk, 20000);
addEventListener('resize', closeRing);
render();
</script>
</body>
</html>
