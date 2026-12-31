// Luce del tachimetro olografico: barra dei giri ad arco, onde che seguono il motore, scintille e righe di scansione. Tutto in uno shader.
// Le misure sono quelle del disegno SVG (riquadro 600 x 266). Se la scheda video non da' WebGL, script.js mostra la barra semplice.
window.Olografico = (canvas) => {
  const gl = canvas.getContext('webgl', { alpha: true, premultipliedAlpha: true, antialias: false, depth: false });
  if (!gl) return null;
  const VS = 'attribute vec2 a;void main(){gl_Position=vec4(a,0.,1.);}';
  const FS = `precision highp float;
uniform vec2 R; uniform float T,V,G,D,H,B;
float hash(float n){return fract(sin(n*91.345)*47453.5453);}
void main(){
  vec2 p=vec2(gl_FragCoord.x/R.x*600.,(1.-gl_FragCoord.y/R.y)*266.);
  float q=(p.x-300.)/300., u=(p.x-34.)/532., arc=64.+22.*q*q, y=p.y-arc;
  vec3 cy=vec3(.10,.86,1.), vi=vec3(.52,.36,1.), re=vec3(1.,.16,.32), am=vec3(1.,.62,.18);
  vec3 cold=mix(cy,vi,smoothstep(.15,G,u)), tint=mix(cy,re,H*.8), c=vec3(0.);
  float inside=smoothstep(-.02,.0,u)*smoothstep(1.02,1.,u), env=pow(max(sin(3.14159*clamp(u,0.,1.)),0.),.55);

  // Vetro scuro: tiene leggibili i numeri anche contro il cielo.
  vec2 b=abs(p-vec2(300.,136.))-vec2(196.,34.);
  float box=length(max(b,0.)), plate=.70*smoothstep(108.,44.,box);

  // Onde: piu' giri, piu' alte e veloci. La derapata le allarga.
  for(int i=0;i<4;i++){
    float k=float(i), w=sin(u*(9.+k*4.7)+T*(1.6+k*.7)*(1.+.4*k)+k*1.9)*.65+sin(u*(21.+k*6.)-T*(2.4+k)+k)*.35;
    float amp=(15.+24.*V+10.*D)*(1.-.13*k)*env, d=abs(y-w*amp);
    float line=1.5/(d+1.2)+.26*exp(-d*d/60.);
    vec3 col=i==1?mix(vi,am,B):i==3?vec3(.95,.3,.85):tint;
    c+=col*line*(.80-.1*k)*mix(.45,1.,smoothstep(.04,-.04,u-V))*env;
  }
  // Barra a tacche, piu' alta verso il limitatore.
  float id=floor(u*56.), f=fract(u*56.), h=8.+7.*u, mid=(id+.5)/56.;
  float cell=smoothstep(.10,.18,f)*smoothstep(.90,.82,f)*smoothstep(h+.8,h-.8,abs(y))*inside;
  float on=smoothstep(.009,-.009,mid-V), hotCell=smoothstep(G-.005,G+.005,mid);
  vec3 seg=mix(cold,re,hotCell);
  float sheen=.72+.28*smoothstep(h,-h,y)+.22*sin(mid*26.-T*7.);
  c+=seg*cell*mix(.17,1.25*sheen,on);
  c+=seg*on*inside*.30*exp(-pow(max(abs(y)-h,0.)/9.,2.));
  // Testa della barra: lampo che corre con i giri.
  float hx=(u-V)*532.;
  c+=mix(vec3(.8,1.,1.),vec3(1.,.75,.7),H)*(exp(-hx*hx/9.)*smoothstep(h+9.,h-3.,abs(y))*.95+.42*exp(-(hx*hx/900.+y*y/500.)))*step(.004,V);
  // Contorni sottili sopra e sotto la barra, con le tacche ogni mille giri.
  c+=tint*inside*.5*(exp(-pow((y-h-7.)/.8,2.))+exp(-pow((y+h+7.)/.8,2.)));
  // Proiettore: riga di luce in basso e fascio che sale.
  float base=p.y-214., side=abs(q);
  c+=tint*(1.1*exp(-base*base/2.2)+.32*exp(-base*base/90.))*smoothstep(.92,.0,side);
  c+=tint*.15*exp(base/70.)*step(base,0.)*smoothstep(.45+(-base)/420.,.1,side);
  // Scintille che salgono.
  for(int i=0;i<2;i++){
    float k=float(i), s=13.+k*8., n=floor(p.x/s), r=hash(n+k*57.), life=fract(r*7.+T*(.10+.22*r)*(1.+V));
    vec2 at=vec2((n+.5+.32*sin(T*1.3+r*20.))*s,214.-life*(120.+70.*r));
    float d=length(p-at); c+=mix(cy,vec3(1.),r)*step(.45,r)*exp(-d*d/(1.1+r))*(1.-life)*smoothstep(0.,.1,life)*1.1*smoothstep(1.,.7,side);
  }
  // Interferenza: righe fini, una fascia che scende e un tremolio appena visibile.
  float scan=.86+.14*sin(p.y*3.1-T*3.), band=exp(-pow((fract(T*.17)*330.-30.-p.y)/11.,2.));
  c*=scan*(.97+.03*sin(T*43.))*(1.+.35*band);
  c+=tint*band*plate*.10;
  c=1.-exp(-c*1.25);
  vec3 glass=mix(vec3(.004,.045,.085),vec3(.08,.010,.035),H*.6);
  float edge=smoothstep(0.,14.,p.x)*smoothstep(600.,586.,p.x)*smoothstep(0.,10.,p.y), light=max(c.r,max(c.g,c.b));
  float a=(plate+light*(1.-plate));
  gl_FragColor=vec4((glass*plate*(1.-light)+c),a)*edge;
}`;
  const make = (type, text) => { const s = gl.createShader(type); gl.shaderSource(s, text); gl.compileShader(s); if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s)); return s; };
  let at, lost = false;
  const start = () => {
    const pr = gl.createProgram();
    gl.attachShader(pr, make(gl.VERTEX_SHADER, VS)); gl.attachShader(pr, make(gl.FRAGMENT_SHADER, FS)); gl.linkProgram(pr); gl.useProgram(pr);
    gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer()); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
    gl.enableVertexAttribArray(0); gl.bindAttribLocation(pr, 0, 'a'); gl.linkProgram(pr); gl.useProgram(pr); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, 0, 0);
    at = {}; for (const k of 'RTVGDHB') at[k] = gl.getUniformLocation(pr, k);
  };
  try { start(); } catch (e) { console.warn('[ench_drift] olografico: ' + e.message); return null; }
  canvas.addEventListener('webglcontextlost', (e) => { e.preventDefault(); lost = true; });
  canvas.addEventListener('webglcontextrestored', () => { start(); lost = false; });

  let hot = 0, wide = 0, blue = 0, size = '';
  /** width e height in pixel; il disegno si ferma a 1100 pixel di larghezza per non pesare in 4K. */
  return (t, width, height, v) => {
    if (lost || width < 2) return;
    const k = Math.min(1, 1100 / width), w = Math.round(width * k), h = Math.round(height * k);
    if (size !== w + 'x' + h) { size = w + 'x' + h; canvas.width = w; canvas.height = h; gl.viewport(0, 0, w, h); }
    hot += ((v.hot ? 1 : 0) - hot) * 0.15; wide += (Math.min(1, v.angle / 60) - wide) * 0.08; blue += ((v.boost ? 1 : 0) - blue) * 0.12;
    gl.uniform2f(at.R, w, h); gl.uniform1f(at.T, t / 1000 % 3600); gl.uniform1f(at.V, v.rpm); gl.uniform1f(at.G, v.red); gl.uniform1f(at.D, wide); gl.uniform1f(at.H, hot); gl.uniform1f(at.B, blue);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
  };
};
