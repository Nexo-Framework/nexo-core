# Legge i luoghi veri con luoghi.lua e prova server.lua e client.lua fuori dal gioco. Uso: py prova.py <nexo-legacy> [file.json]
import sys,json,os
from lupa.lua54 import LuaRuntime
B=sys.argv[1]; R=B+'/server-data/resources/'; M=R+'nexo_mappa/'
ok=ko=0
def c(n,v):
    global ok,ko
    if v: ok+=1
    else: ko+=1; print('KO',n)
def src(f): return open(M+f,encoding='utf8').read()
def carica(r,f):
    for d in ('[nexo]/',''):
        p=R+d+r+'/'+f
        if os.path.exists(p): return open(p,encoding='utf8').read()
def py(t):
    if hasattr(t,'items'):
        k=list(t.keys())
        if k and all(isinstance(i,int) for i in k): return [py(t[i]) for i in range(1,len(k)+1)]
        return {a:py(b) for a,b in t.items()}
    return t
def mk():
    L=LuaRuntime(); g=L.globals(); g.LoadResourceFile=carica; g.jd=lambda s:L.table_from(json.loads(s),recursive=True); g.je=lambda t:json.dumps(py(t))
    L.execute('''json={decode=jd,encode=je} T=1e6 h={} filo={}
    function GetConvar(_,d) return d end function GetResourceState() return 'started' end function GetGameTimer() return T end
    function AddEventHandler(n,f) h[n]=f end RegisterNetEvent=function() end GetCurrentResourceName=function() return 'nexo_mappa' end
    function CreateThread(f) filo[#filo+1]={co=coroutine.create(f),t=T} end function Wait(n) coroutine.yield(n) end function SetTimeout() end
    function gira(ms) local fine=T+ms while T<fine do for _,x in ipairs(filo) do if x.co and T>=x.t then local a,n=coroutine.resume(x.co) if not a then error(n) end if coroutine.status(x.co)=='dead' then x.co=nil else x.t=T+(n or 0) end end end T=T+10 end end
    exports=setmetatable({nexo_zone={elenco=function() return {{300,-600,340,-600,340,-560,300,-560}} end},ench_core={GetPlayer=function(_,id) return G[id] end}},{__call=function() end})
    G={[1]={job='police',duty=true},[2]={job='taxi',duty=true},[3]={job='police',duty=false},[4]={job='medico',duty=true}}
    modo={[1]='rpfull',[2]='rpfull',[3]='rpfull',[4]='rpfull',[5]='gangwar'}
    function Player(id) return {state={gamemode=modo[tonumber(id)]}} end function GetPlayers() return {'1','2','3','4','5'} end
    GlobalState={ench_shops='25.7,-1347.3,29.5;-48.5,-1757.5,29.4',ench_cloth='72.3,-1399.1,29.4',ench_armories='22.0,-1107.0,29.8',ench_deposits='-100.0,-1000.0,30.0',
      ench_garages='garage|g1|Garage Legion|215.8,-810.1,30.7,160|0;sequestro|s1|Sequestro|409.0,-1623.0,29.3,230|50;auto|c1|Concessionaria|-57.0,-1097.0,26.4,0|0',
      ench_houses='c1|Villa Vinewood|-174.3,502.6,137.4',ench_activity='a1|pesca|Pesca al molo|-1850.0,-1250.0,8.6',ench_jobs='corriere|Corriere|477|5|78.0,112.0,81.2|0;meccanico|Meccanico|446|5|-339.0,-136.0,39.0|0'}
    out={} function TriggerClientEvent(n,id,...) out[#out+1]={n=n,id=tostring(id),a={...}} end function TriggerLatentClientEvent(n,id,_,...) TriggerClientEvent(n,id,...) end
    function chiama(n,id,...) source=id h[n](...) end''')
    for f in ('config.lua','luoghi.lua','server.lua'): L.execute(src(f))
    return L
L=mk(); g=L.globals(); D=py(L.eval('LeggiLuoghi()'))
for m,v in D.items():
    print(f"{m:13} {v['nome']:18} punti {len(v['punti']):3} cerchi {len(v['cerchi']):2} linee {len(v['linee'])} aree {len(v['aree'])}", [set(v)-{'nome','punti','cerchi','linee','aree'}] if set(v)-{'nome','punti','cerchi','linee','aree'} else '')
if len(sys.argv)>2: json.dump({k:{a:(b or []) for a,b in v.items()} for k,v in D.items()},open(sys.argv[2],'w',encoding='utf8'),ensure_ascii=False)
for m in ('arena','gungame','gangwar','duello','battleroyale'): c('cerchi '+m,D[m]['cerchi'])
for m in ('drift','moto','motocross','ipower'): c('piste '+m,D[m]['linee'])
c('gang',len({q['c'] for q in D['gangwar']['cerchi']})>=3)
c('zone verdi',D['rpfull']['aree']); c('pvp',D['pvp']['aree'] and D['pvpsquadre']['aree'])
E=L.eval
z=lambda id,**k: L.eval("function(id,t) chiama('nexo_mappa:zonaNuova',id,9,t) return out end")(id,L.table_from({**dict(nome='Rapina in corso',x=10,y=20,r=100,minuti=5,c='#ef4444'),**k}))
ult=lambda: py(g.out[len(list(g.out))])
def esito():
    q=[x for x in py(g.out) if x['n']=='nexo_mappa:esito']; return q[-1]['a'][1]['ok']
z(2); c('taxi no',not esito()); z(3); c('fuori turno no',not esito()); z(5); c('altra modalita no',not esito())
z(1,nome='a'); c('nome corto',not esito()); z(1,x=float('nan')); 
z(1,r=99999,nome='<b>Zona ~r~uno'); c('polizia si',esito())
e=[x for x in py(g.out) if x['n']=='nexo_mappa:emergenze'][-1]['a'][0][0]; c('limiti',e['r']==600 and '<' not in e['n'] and '~' not in e['n'] and e['ente']=='LSPD'); c('solo stessa modalita',not [x for x in py(g.out) if x['n']=='nexo_mappa:emergenze' and x['id']=='5'])
z(1);z(1);z(1); c('massimo tre',not esito())
L.execute("chiama('nexo_mappa:zonaVia',4,1)"); z(1); c('altro ente non toglie',not esito())
L.execute("chiama('nexo_mappa:zonaVia',1,1)"); z(1); c('toglie',esito())
L.execute("chiama('nexo_mappa:chiede',1,-1)"); u=ult(); c('dati',u['n']=='nexo_mappa:dati' and u['a'][0] and u['a'][3]=='LSPD' and len(u['a'][2])==3); v=u['a'][1]
L.execute('T=T+1000'); g.chiama('nexo_mappa:chiede',2,v); u=ult(); c('non rimanda',u['a'][0] is False and len(u['a'])==3)
g.gira(310000); L.execute("chiama('nexo_mappa:chiede',1,-1)"); c('scadute',not ult()['a'][2])
# client
L=mk(); L.execute('''h={} filo={} cb={} out={} nui={} fuoco=false ped=7 vivo=true vita=200 prop=0 wp=nil anim=false auto=false hud={} srv={} foc=false via={}
LocalPlayer={state={gamemode='gangwar'}} function v3(x,y,z) return {x=x+.0,y=y+.0,z=z+.0} end
function GetHashKey(s) return s end function PlayerPedId() return ped end function PlayerId() return 0 end function GetEntityCoords() return v3(100,-1900,20) end function GetEntityHeading() return 90.0 end
function SendNUIMessage(t) nui[#nui+1]=t end function SetNuiFocus(a) foc=a end function IsNuiFocused() return foc end function TriggerEvent(n,a) via[#via+1]={n,a} end
function TriggerServerEvent(n,...) srv[#srv+1]={n=n,a={...}} end function RegisterNUICallback(n,f) cb[n]=f end function RegisterCommand(_,f) apri=f end function RegisterKeyMapping(_,_,_,k) tasto=k end
function IsEntityDead() return not vivo end function GetEntityHealth() return vita end function IsPedInAnyVehicle() return auto end
for _,n in ipairs{'IsPauseMenuActive','IsScreenFadedOut','IsScreenFadingOut','IsPlayerSwitchInProgress','IsPedSwimming','IsPedFalling','IsPedRagdoll','IsPedClimbing','IsEntityAttached'} do _G[n]=function() return false end end
for _,n in ipairs{'RequestModel','RequestAnimDict','SetModelAsNoLongerNeeded','SetEntityCollision','RemoveAnimDict','DisableControlAction','CreateRuntimeTextureFromImage','AddReplaceTexture','RemoveReplaceTexture','SetBlipColour','SetBlipAlpha','AttachEntityToEntity'} do _G[n]=function() end end
function CreateRuntimeTxd() return 1 end function HasModelLoaded() return 1 end function HasAnimDictLoaded() return 1 end function GetPedBoneIndex() return 1 end function CreateObject(_,_,_,_,rete) assert(rete==false) prop=prop+1 return 55 end function DoesEntityExist() return true end function DeleteEntity() prop=prop-1 end
function TaskPlayAnim() anim=true end function StopAnimTask() anim=false end function IsEntityPlayingAnim() return anim end
function GetFirstBlipInfoId(s) if s==8 and wp then return 8 end if s==1 then return 101 end return 0 end function GetNextBlipInfoId() return 0 end function DoesBlipExist(b) return b~=0 end function GetBlipInfoIdCoord(b) return b==8 and v3(wp[1],wp[2],0) or v3(500,500,0) end function GetBlipInfoIdDisplay() return 2 end
function GetStreetNameAtCoord() return 1,0 end function GetStreetNameFromHashKey() return 'Grove Street' end function GetNameOfZone() return 'DAVIS' end function GetLabelText() return 'Davis' end
function GetPlayerTeam() return 2 end function GetActivePlayers() return {0,1} end function GetPlayerServerId(p) return p end function GetStateBagValue() return 'gangwar' end function GetPlayerPed() return 9 end
function SetNewWaypoint(x,y) wp={x,y} end function SetWaypointOff() wp=nil end function GetGroundZFor_3dCoord() return true,30.0 end function ReplaceHudColourWithRgba(i,r,g,b) hud[i]={r,g,b} end
function AddBlipForRadius() return 3 end function RemoveBlip() end''')
for f in ('config.lua','client.lua'): L.execute(src(f))
g=L.globals(); L.execute("cb.pronta({},function() end) h['ench_gangwar:client:zones']('1,2,3,60,-1,0,Grove Street;1,2,3,60,1,40,Davis, sud')")
g.apri(); g.apri(); c('una richiesta',len(list(g.srv))==1); c('tasto M',g.tasto=='M')
L.execute("h['nexo_mappa:dati']({gangwar={punti={}}},5,{},nil)"); g.gira(600)
n=py(g.nui); c('aperta',n[0]['a']=='apri' and 'luoghi' in n[0] and g.foc is True and g.prop==1 and g.anim); c('gang vive',n[0]['io']['gang'][1]=={'n':'Davis, sud','o':1,'p':40}); c('segnali e amici',len(n[0]['io']['segnali'])==1 and len(n[0]['io']['amici'])==1)
L.execute("cb.segna({x=5,y=6},function() end)"); g.gira(300); c('segnaposto',py(g.nui)[-1]['io']['wx']==5)
L.execute("cb.colori({accento='#010203',sfondo='x',percorso='#ff0000'},function() end)"); c('colori',g.hud[142][1]==255 and g.hud[117] is None)
L.execute("cb.chiudi({},function() end)"); c('chiusa',g.foc is False and g.prop==0 and not g.anim); g.gira(1000); k=len(list(g.nui)); g.gira(1000); c('ferma',len(list(g.nui))==k)
g.apri(); L.execute("h['nexo_mappa:dati'](false,5,{},nil)"); c('non rimanda i luoghi','luoghi' not in py(g.nui)[-1]); g.gira(50); g.vita=150; g.gira(600); c('colpito: si chiude',g.foc is False and g.prop==0)
g.vita=200; L.execute("h['ench_nui:client:menu']('inventory')"); s=len(list(g.srv)); g.apri(); c('menu aperto',len(list(g.srv))==s); L.execute("h['ench_nui:client:menu'](nil)")
g.vivo=False; g.apri(); c('morto',len(list(g.srv))==s); g.vivo=True; g.auto=True; g.apri(); L.execute("h['nexo_mappa:dati'](false,5,{},nil)"); g.gira(300); c('in auto senza tablet',g.foc is True and g.prop==0)
print('ok',ok,'ko',ko); sys.exit(ko>0)
