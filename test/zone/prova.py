import sys,re
from lupa.lua54 import LuaRuntime
B=sys.argv[1]
def src(f): return re.sub(r'`(\w+)`',lambda m:"GetHashKey('%s')"%m[1],open(B+'/'+f,encoding='utf8').read())
ok=ko=0
def c(n,v):
    global ok,ko
    if v: ok+=1
    else: ko+=1; print('KO',n)
COM='''
function GetConvar() return 'it' end function GetHashKey(s) return s end function vector3(x,y,z) return {x=x,y=y,z=z} end
json={encode=function(t) return t.text end}
exports=function(n,f) _G['exp_'..n]=f end handlers={} function AddEventHandler(n,f) handlers[n]=f end function GetCurrentResourceName() return 'nexo_zone' end
function DoesEntityExist(e) return e~=nil and e~=0 end
'''
def mk():
    L=LuaRuntime(); L.execute(COM); return L
# server
L=mk(); L.execute('''modo={} pos={} annullato=false
function Player(id) return {state={gamemode=modo[tonumber(id)]}} end function GetPlayerPed(id) return tonumber(id) end
function GetEntityCoords(e) return pos[e] end function NetworkGetEntityFromNetworkId(n) return pos[n] and n or 0 end function CancelEvent() annullato=true end
function colpo(da,a) annullato=false handlers.weaponDamageEvent(tostring(da),{hitGlobalId=a,hitGlobalIds={a}}) return annullato end''')
for f in('config.lua','zone.lua','server.lua'): L.execute(src(f))
g=L.globals(); c('angoli',L.eval('#exp_elenco()==3 and #exp_elenco()[1]==8'))
P={'osp':(311.3,-592.4,43.3),'osp_ingresso':(298.34,-584.54,43.3),'garage':(335.1,-585.3,28.5),'2f':(336,-586,35),'5f':(335,-580,47),'tetto':(334,-582,74),
'caffe':(294.74,-966.5,29.4),'caffe_porta':(294.74,-963,29.4),'cyber':(334.65,-910.12,29.3),'frigo':(337.64,-912.16,29.3)}
F={'strada':(230,-800,30),'lontano':(0,0,72),'strada2':(297,-940,29),'sopra_cyber':(334,-910,60),'sud_osp':(330,-660,43)}
for n,p in P.items(): c('dentro '+n,L.eval('ZonaDi(vector3(%f,%f,%f))'%p) is not None)
for n,p in F.items(): c('fuori '+n,L.eval('ZonaDi(vector3(%f,%f,%f))'%p) is None)
def setp(i,m,p): g.modo[i]=m; g.pos[i]=L.eval('vector3(%f,%f,%f)'%p)
for m in('rpfull','rpsemi'):
    setp(1,m,P['osp']);setp(2,m,F['strada']);setp(3,m,P['cyber']);setp(4,m,F['lontano'])
    c('dentro>fuori',g.colpo(1,2)); c('fuori>dentro',g.colpo(2,1)); c('dentro>dentro',g.colpo(1,3)); c('fuori>fuori passa',not g.colpo(2,4)); c('rete ignota passa',not g.colpo(2,99))
    L.execute("annullato=false handlers.explosionEvent('2',{posX=311.3,posY=-592.4,posZ=43.3})"); c('esplosione',g.annullato)
    L.execute("annullato=false handlers.explosionEvent('2',{posX=0,posY=0,posZ=70})"); c('esplosione fuori',not g.annullato)
    L.execute("annullato=false handlers.startProjectileEvent('1',{})"); c('lancio',g.annullato)
for m in('gangwar','zombie','lobby','pvp'):
    setp(1,m,P['osp']);setp(2,m,F['strada']); c('altra modalita '+m,not g.colpo(1,2) and not g.colpo(2,1))
# client: thread con coroutine
L=mk(); L.execute('''T=0 ped=7 arma='WEAPON_PISTOL' dove=vector3(0,0,72) LocalPlayer={state={gamemode='rpfull'}} note={} spento={} fuoco=0 blipn=0 prove={} filo={}
function TriggerEvent(n,t) note[#note+1]=t end function PlayerId() return 0 end function PlayerPedId() return ped end function GetEntityCoords() return dove end
function DisablePlayerFiring() fuoco=T end function DisableControlAction(_,t) spento[t]=T end function GetSelectedPedWeapon() return arma end
function SetCurrentPedWeapon(p,w) arma=w end function GetGameTimer() return T end function SetEntityProofs(p,b) prove[p]=b end
function AddBlipForArea() blipn=blipn+1 return blipn end function RemoveBlip() blipn=blipn-1 end
for _,n in ipairs{'SetBlipRotation','SetBlipColour','SetBlipAlpha','SetBlipDisplay','SetBlipAsShortRange','SetBlipHiddenOnLegend'} do _G[n]=function(_,v) assert(v~=nil) end end
function CreateThread(f) filo[#filo+1]={co=coroutine.create(f),t=T} end function Wait(n) coroutine.yield(n) end
function gira(ms) local fine=T+ms while T<fine do for _,x in ipairs(filo) do if x.co and T>=x.t then local ok,n=coroutine.resume(x.co) if not ok then error(n) end if coroutine.status(x.co)=='dead' then x.co=nil else x.t=T+(n or 0) end end end T=T+10 end end''')
for f in('config.lua','zone.lua','client.lua'): L.execute(src(f))
g=L.globals(); n=lambda:len(list(g.note))
g.gira(1000); c('fuori libero',g.arma=='WEAPON_PISTOL' and n()==0 and g.fuoco==0); c('mappa',g.blipn==3)
L.execute('dove=vector3(311.3,-592.4,43.3)'); g.gira(1000)
c('arma via',g.arma=='WEAPON_UNARMED'); c('un avviso',n()==1); c('protetto',g.prove[7] is True); c('tasti',g.spento[140]>1900 and g.spento[24]>1900 and g.fuoco>1900)
g.gira(2000); g.arma='WEAPON_KNIFE'; g.gira(100); c('non si estrae',g.arma=='WEAPON_UNARMED' and n()==2)
for _ in range(5): g.arma='WEAPON_KNIFE'; g.gira(100)
c('avviso non ripetuto',n()==2)
g.ped=8; g.gira(100); c('personaggio nuovo',g.prove[8] is True and g.prove[7] is False)
L.execute('dove=vector3(0,0,72)'); g.gira(600); g.arma='WEAPON_KNIFE'; f0=g.fuoco; g.gira(600)
c('uscita',g.prove[8] is False and g.arma=='WEAPON_KNIFE' and n()==3 and g.fuoco==f0)
L.execute('dove=vector3(334.65,-910.12,29.3)'); g.gira(500); L.execute("LocalPlayer.state.gamemode='gangwar'"); g.gira(600); g.arma='WEAPON_KNIFE'; g.gira(300)
c('altra modalita',g.arma=='WEAPON_KNIFE' and g.prove[8] is False and g.blipn==0)
L.execute("LocalPlayer.state.gamemode='lobby'"); g.gira(500); c('lobby',g.arma=='WEAPON_KNIFE')
L.execute("LocalPlayer.state.gamemode='rpsemi'"); g.gira(500); c('semi rp',g.arma=='WEAPON_UNARMED' and g.blipn==3)
L.execute("handlers.onResourceStop('nexo_zone')"); g.gira(100); c('spegnimento',g.prove[8] is False and g.blipn==0)
print('ok',ok,'ko',ko)
