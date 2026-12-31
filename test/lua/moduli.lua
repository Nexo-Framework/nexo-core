-- Prove di nexo_telefono e nexo_sporgenza: scena 3D finta (personaggio, telefono agganciato, telecamera) sopra il FiveM in miniatura della base.
W_DIR = arg[1] or '.'
local M = arg[2] or '../../server-data/resources/[nexo]/'
local pass, fail = 0, 0
local function check(what, got, ...)
    local want = true
    if select('#', ...) > 0 then want = (...) end
    if got == want then pass = pass + 1 print('  ok ' .. what) else fail = fail + 1 print(('  NO %s: %s invece di %s'):format(what, tostring(got), tostring(want))) end
end
local W, S, V
local rad = math.rad
local function rotate(v, h) local c, s = math.cos(rad(h)), math.sin(rad(h)) return V(3, v.x * c - v.y * s, v.x * s + v.y * c, v.z) end
-- posa del telefono rispetto al personaggio: schermo inclinato verso la testa
local function propAxes(e)
    local t = rad(S.tilt or 40)
    local up, normal, right = V(3, 0, math.sin(t), math.cos(t)), V(3, 0, -math.cos(t), math.sin(t)), V(3, 1, 0, 0)
    return rotate(right, S.heading), rotate(normal, S.heading), rotate(up, S.heading)
end
local function world(opts)
    local file = assert(io.open(W_DIR .. '/fivem.lua')) local text = file:read('a') file:close()
    -- data_file 'tipo' 'file' sono due chiamate di fila
    W = assert(load((text:gsub('else res%.meta%[k%] = v end', "else res.meta[k] = v return function() end end")), '@fivem.lua'))()
    V = W.vec
    S = { pos = V(3, 200, -900, 30), heading = opts.heading or 30, speed = 0, menu = nil, cams = {}, active = -1, rendering = -1, props = {}, next = 500, controls = {}, disabled = {}, anims = {}, pushes = {}, keep = false, aspect = 16 / 9, floats = {} }
    local R = W.returns
    local function isfloat(name, ...) for i, v in ipairs({ ... }) do if math.type(v) == 'integer' then S.floats[#S.floats + 1] = name .. '#' .. i end end end
    R.PlayerPedId = function(_, pid) return 1000 + pid end
    R.PlayerId = function(_, pid) return pid end
    R.GetPlayerPed = function(_, _, id) return 1000 + tonumber(id) end
    R.GetPlayerServerId = function(_, _, p) return p end
    R.GetActivePlayers = function() return { table.unpack(W.clients) } end
    R.DoesEntityExist = function(_, _, e) return e >= 1000 or S.props[e] ~= nil end
    R.GetEntityCoords = function(_, _, e) return e > 1001 and S.pos + V(3, 3, 0, 0) or S.pos end
    R.GetEntityHeading = function() return S.heading end
    R.GetEntityForwardVector = function() return rotate(V(3, 0, 1, 0), S.heading) end
    R.GetEntitySpeed = function() return S.speed end
    R.IsEntityVisible = function() return true end
    R.IsModelInCdimage = function() return not S.nomodel end
    R.HasModelLoaded = function() return true end
    R.HasAnimDictLoaded = function() return true end
    R.GetModelDimensions = function() if S.vero then return V(3, -0.0362, -0.00415, -0.0723), V(3, 0.0362, 0.00555, 0.0723) end return V(3, -0.036, -0.005, -0.075), V(3, 0.036, 0.005, 0.075) end
    R.CreateObject = function() S.next = S.next + 1 S.props[S.next] = true S.made = (S.made or 0) + 1 return S.next end
    R.DeleteEntity = function(_, _, e) if S.cams[S.active] and S.cams[S.active].prop == e and S.rendering == S.active then S.badOrder = true end S.props[e] = nil end
    R.GetOffsetFromEntityInWorldCoords = function(_, _, e, x, y, z)
        if e >= 1000 then return S.pos + rotate(V(3, x, y, z), S.heading) end
        local ax, ay, az = propAxes(e)
        local tr = rad((S.tilt2 or 0) * (S.verso or 1)) x, z = x * math.cos(tr) + z * math.sin(tr), z * math.cos(tr) - x * math.sin(tr)
        x, y, z = x + (S.off and S.off.x or 0), y + (S.off and S.off.y or 0), z + (S.off and S.off.z or 0)
        return S.pos + rotate(V(3, 0.08, 0.38, 0.30), S.heading) + ax * x + ay * (-y) + az * z -- lo schermo e' sulla faccia -y
    end
    R.AttachEntityToEntity = function(_, _, e, p, b, x, y, z, rx, ry, rz) isfloat('Attach', x, y, z, rx, ry, rz) S.off, S.tilt2, S.moves = V(3, x, y, z), ry, (S.moves or 0) + 1 end
    R.GetPedBoneCoords = function(_, _, _, bone)
        if bone == 64016 or bone == 64017 then
            local ax, ay, az = propAxes(1)
            local t = S.thumb or { V(3, 0.030, -0.022, -0.030), V(3, 0.012, -0.016, -0.004) }
            local q = t[bone - 64015]
            return S.pos + rotate(V(3, 0.08, 0.38, 0.30), S.heading) + ax * q.x + ay * (-q.y) + az * q.z
        end
        return S.pos + rotate(V(3, 0, 0.02, 0.62), S.heading) end
    R.TaskPlayAnim = function(_, _, ped, dict, clip, bi, bo, dur, flag, rate) isfloat('TaskPlayAnim', bi, bo, rate) S.anims[ped] = dict .. '/' .. clip S.lastFlag = flag end
    R.StopAnimTask = function(_, _, ped, dict, clip, b) isfloat('StopAnimTask', b) if S.anims[ped] == dict .. '/' .. clip then S.anims[ped] = nil end end
    R.IsEntityPlayingAnim = function(_, _, ped, dict, clip) return S.anims[ped] == dict .. '/' .. clip end
    R.SetPedCurrentWeaponVisible = function(_, _, _, v) S.weapon = v end
    R.CreateCam = function() S.next = S.next + 1 S.cams[S.next] = { fov = 50 } return S.next end
    R.DestroyCam = function(_, _, c) S.cams[c] = nil if S.rendering == c then S.rendering = -1 end end
    R.GetRenderingCam = function() return S.rendering end
    R.RenderScriptCams = function(_, _, on) if on then S.rendering = S.next else S.rendering = -1 end end
    R.AttachCamToEntity = function(_, _, c, e, x, y, z) S.cams[c].prop, S.cams[c].off, S.active, S.cam = e, V(3, x, y, z), c, true end
    R.SetCamRot = function(_, _, c, x, y, z) isfloat('SetCamRot', x, y, z) S.cams[c].rot = V(3, x, y, z) end
    R.SetCamFov = function(_, _, c, f) isfloat('SetCamFov', f) S.cams[c].fov = f end
    R.SetCamCoord = function(_, _, c, x, y, z) S.cams[c].at = V(3, x, y, z) end
    R.PointCamAtCoord = function(_, _, c) S.cams[c].point = true end
    R.GetFinalRenderedCamCoord = function() local c = S.cams[S.active] return R.GetOffsetFromEntityInWorldCoords(nil, nil, c.prop, c.off.x, c.off.y, c.off.z) end
    -- il gioco vero disegnava il telefono piu' in alto del calcolato: qui la telecamera "vera" e' girata di 8 gradi
    R.GetFinalRenderedCamRot = function() local r = S.cams[S.active].rot return V(3, r.x - 8, r.y, r.z + 2) end
    R.GetFinalRenderedCamFov = function() return S.cams[S.active].fov * 1.1 end
    R.GetAspectRatio = function() return S.aspect end
    R.GetFrameTime = function() return 0.016 end
    R.IsPedInAnyVehicle = function() return S.car or false end
    R.GetVehiclePedIsIn = function() return 2000 end
    R.GetPedInVehicleSeat = function() return 1001 end
    R.DisableAllControlActions = function() S.allOff = W.now end
    R.EnableControlAction = function(_, _, _, c) S.controls[c] = W.now end
    R.DisableControlAction = function(_, _, _, c) S.disabled[c] = W.now end
    R.IsPlayerFreeAiming = function() return S.aim or false end
    R.IsPedArmed = function() return true end
    R.IsInputDisabled = function() return true end
    R.GetGameplayCamRot = function() return V(3, -5, 0, S.heading) end
    R.IsPedInCover = function() return S.cover or false end
    R.GetPedParachuteState = function() return -1 end
    R.GetShapeTestResult = function() return 2, S.wall and 1 or 0, V(3, 0, 0, 0), V(3, 0, 0, 0), 0 end
    R.GetCamCoord = function(_, _, c) return S.cams[c].at end
    R.GetGameplayCamCoord = function() return S.pos + rotate(V(3, 0.3, -1.5, 0.7), S.heading) end
    R.GetShapeTestResult = function() return 2, (S.wall or S.hit) and 1 or 0, S.hit or V(3, 0, 0, 0), V(3, 0, 0, 0), 0 end
    R.SetGameplayCamRelativeHeading = function(_, _, h) S.aimYaw = h end
    R.SetGameplayCamRelativePitch = function(_, _, p) S.aimPitch = p end
    -- schermo sul modello: pagina fuori schermo e render target
    S.vero, S.dui, S.draws, S.rt = opts.vero, { msgs = {}, mouse = {} }, 0, {}
    R.GetActiveScreenResolution = function() return 2560, 1440 end
    R.CreateDui = function(_, _, url, w, h) isfloat('niente') S.dui.url, S.dui.w, S.dui.h, S.dui.alive = url, w, h, true return 77 end
    R.SetDuiUrl = function(_, _, _, url) S.dui.url = url S.dui.changed = true end
    R.DestroyDui = function() S.dui.alive = false end
    R.SendDuiMessage = function(_, _, _, t) table.insert(S.dui.msgs, t) end
    R.SendDuiMouseMove = function(_, _, _, x, y) table.insert(S.dui.mouse, ('m%d,%d'):format(x, y)) end
    R.SendDuiMouseDown = function(_, _, _, b) table.insert(S.dui.mouse, 'd' .. b) end
    R.SendDuiMouseUp = function(_, _, _, b) table.insert(S.dui.mouse, 'u' .. b) end
    R.SendDuiMouseWheel = function(_, _, _, y) table.insert(S.dui.mouse, 'w' .. y) end
    R.IsNamedRendertargetRegistered = function(_, _, t) return S.rt.reg == t and 1 or false end
    R.RegisterNamedRendertarget = function(_, _, t) S.rt.reg = t end
    R.LinkNamedRendertarget = function(_, _, m) if not opts.senzaSchermo then S.rt.model = m end end
    R.IsNamedRendertargetLinked = function(_, _, m) return S.rt.model == m and 1 or false end
    R.GetNamedRendertargetRenderId = function() return 9 end
    R.ReleaseNamedRendertarget = function() if S.drewAt == W.now then S.badOrder = true end S.rt = {} end
    R.SetTextRenderId = function(_, _, id) S.rt.on = id == 9 end
    R.GetDefaultScriptRendertargetRenderId = function() return 1 end
    R.DrawSprite = function(_, _, txd, tex, x, y, w, h, r) isfloat('DrawSprite', x, y, w, h, r) if S.rt.on and next(S.props) then S.draws, S.drewAt = S.draws + 1, W.now end end
    R.DrawRect = function(_, _, x, y, w, h) isfloat('DrawRect', x, y, w, h) end
    R.GetEntityModel = function() return 555 end
    local kvp = opts.kvp or {}
    if not opts.vero then kvp.nexo_telefono_modello = kvp.nexo_telefono_modello or 'moderno' end
    R.SetResourceKvp = function(_, _, k, v) kvp[k] = v end
    R.GetResourceKvpString = function(_, _, k) return kvp[k] end
    S.kvp = kvp
    W.start('ench_core', nil, { ['fxmanifest.lua'] = "server_script 's.lua'", ['s.lua'] = '' })
    W.start('ench_nui', nil, { ['fxmanifest.lua'] = "client_script 'c.lua'", ['c.lua'] = [[
        Got = { phone = {}, poses = {}, keep = {}, views = {}, says = {} }
        AddEventHandler('ench_nui:client:push', function(t) local m = json.decode(t) if m.action == 'phonePose' then table.insert(Got.poses, m) elseif m.action:find('^phone') then table.insert(Got.phone, t) else table.insert(Got.says, m) end end)
        AddEventHandler('ench_nui:client:keepInput', function(v) table.insert(Got.keep, v) end)
        AddEventHandler('ench_nui:client:aimCam', function(v) Got.aimCam = v end)
        AddEventHandler('ench_nui:client:view', function(w, v) table.insert(Got.views, w .. tostring(v)) end)
    ]] })
end
local function nui(pid) return W.res.ench_nui.clients[pid or 1] end
local function menu(name, linked)
    W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:menu', name) end)
    if name == 'phone' and linked then W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:mod:telefono', 'pronto', '') end) end
end
local function frames(ms) for _ = 1, ms // 16 do W.run(16) end end
local function last() local p = nui().Got.poses return p[#p] end
local function command(name, ...) local c = W.commands['client1:' .. name] local a = { ... } W.on('nexo_telefono', 1, function() c.f(0, a) end) end
local function ending(where)
    for _, e in ipairs(W.errors) do fail = fail + 1 print('  ERRORE ' .. where .. ': ' .. e) end
    for _, l in ipairs(W.log) do if l:find('nexo_telefono%]') and not l:find('modello non trovato') then fail = fail + 1 print('  LOG ' .. l) end end
    check(where .. ': numeri decimali giusti', table.concat(S.floats, ' '), '')
    check(where .. ': telecamera fermata prima di togliere il telefono', S.badOrder, nil)
end
local function camsLeft() local n = 0 for _ in pairs(S.cams) do n = n + 1 end return n end
local function propsLeft() local n = 0 for _ in pairs(S.props) do n = n + 1 end return n end

print('telefono: apertura con aggancio')
for _, view in ipairs({ 'spalla', 'occhi' }) do for _, heading in ipairs({ 30, 200, -95 }) do
    world({ heading = heading, kvp = { nexo_telefono_visuale = view } }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono')
    menu('phone', true)
    check(view .. ' nascosto mentre lo prende', last().pose, 'wait')
    frames(3000)
    local p = last()
    check(view .. ' ' .. heading .. ' pagina sul telefono', p.pose, 'hand')
    if p.p then
        local c = {} for i = 1, 8 do c[i] = p.p[i] / 10000 end
        local e = W.res.nexo_telefono.clients[1]
        local x, y, h = e.Geo.box(c)
        check(view .. ' centrato', math.abs(x - 0.5) < 0.01 and math.abs(y - 0.5) < 0.01)
        check(view .. ' altezza giusta', math.abs(h - (view == 'occhi' and 0.60 or 0.66)) < 0.03)
        check(view .. ' dritto (sinistra a sinistra, alto in alto)', c[1] < c[3] and c[7] < c[5] and c[2] < c[8] and c[4] < c[6])
        -- la posizione mandata alla pagina coincide con quella disegnata dal "gioco"
        local lens = e.Geo.lens(W.returns.GetFinalRenderedCamCoord(), (function() local r = W.returns.GetFinalRenderedCamRot() return e.Geo.direction(rad(r.z), rad(r.x)) end)(), W.returns.GetFinalRenderedCamFov(), S.aspect)
        local id = next(S.props)
        local function pt(x2, z2) return W.returns.GetOffsetFromEntityInWorldCoords(nil, nil, id, x2, -0.005, z2) end
        local tx, ty = e.Geo.project(lens, pt(-0.036, 0.075))
        local bx, by = e.Geo.project(lens, pt(0.036, -0.075))
        check(view .. ' combacia col modello', math.abs(tx - c[1]) < 0.004 and math.abs(ty - c[2]) < 0.004 and math.abs(bx - c[5]) < 0.004 and math.abs(by - c[6]) < 0.004)
    end
    check('si cammina', S.controls[32] ~= nil and S.allOff ~= nil and nui().Got.keep[#nui().Got.keep], true)
    check('non si spara', S.controls[24], nil)
    check('altre telecamere fermate', nui().Got.views[1], 'telefonotrue')
    local count = #nui().Got.poses
    S.speed = 1.5 frames(500)
    check('da fermo il pannello non si muove', #nui().Got.poses, count)
    S.heading = S.heading + 40 frames(200)
    check('girandosi il telefono resta al suo posto', #nui().Got.poses, count)
    S.speed = 0
    menu(nil) frames(1500)
    check('chiuso: niente oggetti', propsLeft(), 0) check('chiuso: niente telecamere', camsLeft(), 0)
    check('chiuso: visuale del gioco', S.rendering, -1) check('chiuso: arma visibile', S.weapon, true)
    check('chiuso: animazioni finite', S.anims[1001], nil)
    check('altre telecamere ripartono', nui().Got.views[#nui().Got.views], 'telefonofalse')
    local before = W.now
    menu('phone', true) frames(1700)
    check('seconda apertura piu\' veloce', last().pose, 'hand')
    ending(view)
end end

print('telefono: scrivere, cambio visuale, fotocamera, auto')
world({}) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) frames(2500)
local function page(what, text) W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:mod:telefono', what, text) end) frames(100) end
page('scrive', '1') check('scrivendo i tasti restano alla pagina', nui().Got.keep[#nui().Got.keep], false)
page('scrive', '0') check('poi si cammina di nuovo', nui().Got.keep[#nui().Got.keep], true)
command('nexo_telefono_visuale') frames(2000) check('V: prima persona', S.kvp.nexo_telefono_visuale, 'occhi') check('ancora sul telefono', last().pose, 'hand')
command('nexo_telefono_visuale') frames(1500) check('V: classica, telefono al centro', last().pose, 'center') check('classica: telecamera di fronte', S.cams[S.rendering] and S.cams[S.rendering].point, true)
command('telefono', 'spalla') frames(2500) check('/telefono spalla', last().pose, 'hand')
W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:view', 'foto', true) end) frames(300)
check('fotocamera aperta: al centro', last().pose, 'center') check('fotocamera aperta: telecamera libera', S.rendering, -1)
W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:view', 'foto', false) end) frames(2000) check('fotocamera chiusa: di nuovo in mano', last().pose, 'hand')
S.car = true frames(3500) check('in auto', S.anims[1001], 'cellphone@in_car@ds/cellphone_text_read_base') check('in auto sul telefono', last().pose, 'hand')
S.car = false frames(200) S.aim = true frames(200) check('mira: telefono via', propsLeft(), 0) check('mira: pagina al centro', last().pose, 'center') S.aim = false frames(3000) check('dopo la mira torna in mano', last().pose, 'hand')
command('telefono', 'modello', 'ifruit') frames(3000) check('cambio modello', last().pose, 'hand')
command('telefono') check('uso scritto a schermo', nui().Got.says[#nui().Got.says].text:find('ifruit') ~= nil)
W.on('nexo_telefono', 1, function(e) e.TriggerEvent('onClientResourceStop', 'nexo_telefono') end) check('fermare la risorsa pulisce', propsLeft() + camsLeft(), 0) check('e la pagina torna al centro', last().pose, 'center')
ending('uso')

print('telefono: base senza aggancio, altri casi')
world({}) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', false) frames(2500)
check('base vecchia: telefono in mano', propsLeft(), 1) check('base vecchia: visuale classica', S.cams[S.rendering] and S.cams[S.rendering].point, true) check('base vecchia: tastiera alla pagina', #nui().Got.keep, 0)
menu('shop') frames(1500) check('aperto il negozio: telefono via', propsLeft() + camsLeft(), 0) ending('base vecchia')
world({}) W.join(1) S.nomodel = true W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) frames(1500)
check('modello mancante: telefono al centro', last().pose, 'center') check('modello mancante: animazione tolta', S.anims[1001], nil) ending('modello mancante')
world({}) W.join(1) S.rendering = 77 S.cams[77] = {} W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) frames(5500)
check('telecamera di un altro script: non la tocca', S.rendering, 77) check('e il telefono va al centro', last().pose, 'center') ending('altra telecamera')

print('telefono: visto dagli altri')
world({}) W.join(1) W.join(2) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) frames(3000)
check('state bag scritto dal server', W.bags['player:1'].nexoTelefono, 'moderno') check('il secondo giocatore ne crea uno', propsLeft(), 2)
menu(nil) frames(2500) check('chiuso: spariti tutti e due', propsLeft(), 0)
W.fromClient(2, 'nexo_telefono:inMano', 'prop_inventato') W.fromClient(2, 'nexo_telefono:inMano', { 1 }) W.run(500) check('nome inventato rifiutato', (W.bags['player:2'] or {}).nexoTelefono or false, false)
ending('altri')

print('telefono: schermo sul modello')
do
    local function mod(what, text) W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:mod:telefono', what, text or '') end) end
    local function has(list, piece) for _, t in ipairs(list) do if t:find(piece, 1, true) then return true end end return false end
    world({ vero = true }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono')
    W.on('ench_core', nil, function(e) e.TriggerClientEvent('ench_core:client:mode', 1, 'lobby') end) frames(100)
    check('pagina', S.dui.url, 'https://cfx-nui-ench_nui/ui/index.html#telefono') check('misura', S.dui.w .. 'x' .. S.dui.h, '1024x2048')
    mod('schermo', '1024') check('saluto alla pagina', has(S.dui.msgs, 'phoneHello'))
    menu('phone', true) check('nascosto mentre lo prende', last().pose, 'wait') check('telefono aperto anche di la\'', has(S.dui.msgs, '"phone"'))
    frames(400) check('schermo acceso gia\' mentre lo alza', S.draws > 5) check('pannello tolto', last().pose, 'model') check('pagine collegate', has(nui().Got.phone, 'phoneLink'))
    frames(2500)
    local p = last().p check('angoli per il mouse', p and #p, 8)
    -- gli angoli sono quelli dello schermo vero (66,8 x 138,8 mm), non della scocca
    local e = W.res.nexo_telefono.clients[1]
    local rr = W.returns.GetFinalRenderedCamRot()
    local lens = e.Geo.lens(W.returns.GetFinalRenderedCamCoord(), e.Geo.direction(rad(rr.z), rad(rr.x)), W.returns.GetFinalRenderedCamFov(), S.aspect)
    local id = next(S.props)
    local tx, ty = e.Geo.project(lens, W.returns.GetOffsetFromEntityInWorldCoords(nil, nil, id, -0.0334, -0.00395, 0.0694))
    local bx, by = e.Geo.project(lens, W.returns.GetOffsetFromEntityInWorldCoords(nil, nil, id, 0.0334, -0.00395, -0.0694))
    check('combaciano con lo schermo del modello', math.abs(tx - p[1] / 10000) < 0.004 and math.abs(ty - p[2] / 10000) < 0.004 and math.abs(bx - p[5] / 10000) < 0.004 and math.abs(by - p[6] / 10000) < 0.004)
    mod('mouse', 'm;5000;5000') mod('mouse', 'd;10000;0') mod('mouse', 'u') mod('mouse', 'w;0;0;-120')
    check('mouse', table.concat(S.dui.mouse, ' '), 'm511,1023 m1023,0 dleft uleft m0,0 w-120')
    mod('campo', '{"v":"ciao","max":20,"area":false}') frames(50) check('si scrive: tasti fermi', nui().Got.keep[#nui().Got.keep], false) check('casella alla pagina principale', has(nui().Got.phone, 'ciao'))
    mod('testo', 'ciao a "tutti"') check('testo allo schermo', has(S.dui.msgs, 'ciao a \\"tutti\\"')) mod('invio') check('invio', has(S.dui.msgs, 'phoneEnter'))
    mod('campo', 'null') frames(50) check('finito di scrivere: si cammina', nui().Got.keep[#nui().Got.keep], true)
    mod('salva', '{"k":"nexo-mirino","v":"{}"}') check('preferenza alla pagina principale', has(nui().Got.phone, 'nexo-mirino'))
    mod('avviso', '{"kind":"ok","text":"fatto"}') check('avviso', nui().Got.says[#nui().Got.says].text, 'fatto')
    mod('msg', '{"action":"stats","cash":5}') check('soldi allo schermo', has(S.dui.msgs, '"cash":5'))
    local n = #nui().Got.poses
    W.on('ench_nui', 1, function(x) x.TriggerEvent('ench_nui:client:view', 'foto', true) end) frames(6000) check('fotocamera: visuale libera', S.rendering, -1) check('fotocamera: nessun pannello', last().pose, 'model')
    W.on('ench_nui', 1, function(x) x.TriggerEvent('ench_nui:client:view', 'foto', false) end) frames(3000) check('dopo la foto torna sul modello', last().pose == 'model' and last().p ~= nil) check('inquadrato di nuovo', S.rendering ~= -1)
    command('telefono', 'classica') frames(1500) check('classica: pannello', last().pose, 'center')
    command('telefono', 'occhi') frames(2500) check('occhi: sul modello', last().pose, 'model')
    mod('pannello', 'gallery') frames(200) check('galleria: passa al pannello', last().pose, 'hand') check('app da aprire', has(nui().Got.phone, 'gallery'))
    menu(nil) frames(100) local d = S.draws check('riponendo lo schermo e\' ancora sul modello', S.draws > 0) frames(1500)
    check('render target liberato', S.rt.reg, nil) check('niente oggetti ne\' telecamere', propsLeft() + camsLeft(), 0) check('schermo spento di la\'', S.dui.msgs[#S.dui.msgs]:find('"menu":""') ~= nil)
    menu('phone', true) frames(3000) check('riaperto: di nuovo sul modello', last().pose, 'model') check('la pagina e\' la stessa', S.dui.alive, true)
    S.car = true frames(3500) check('in auto: sul modello', last().pose, 'model') S.car = false
    menu(nil) frames(100) menu('phone', true) frames(3500) check('chiuso e riaperto subito', last().pose, 'model')
    ending('schermo')
    world({ vero = true }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) frames(3000) check('pagina ancora in caricamento: nascosto', last().pose, 'wait') frames(2500) check('poi il pannello', last().pose, 'hand') mod('schermo', '1024') frames(500) check('non cambia a meta\'', last().pose, 'hand')
    menu(nil) frames(1500) menu('phone', true) frames(3000) check('dalla volta dopo e\' sul modello', last().pose, 'model') ending('lenta')
    world({ vero = true }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) menu(nil) frames(14000) check('secondo indirizzo', S.dui.url, 'nui://ench_nui/ui/index.html#telefono') frames(14000) check('ench_nui vecchio: pagina chiusa', S.dui.alive, false) menu('phone', true) frames(3000) check('ench_nui vecchio: pannello', last().pose, 'hand') W.log = {} ending('vecchio')
    world({ vero = true, senzaSchermo = true }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) mod('schermo', '1024') frames(6000) check('modello senza schermo: pannello', last().pose, 'hand') W.log = {} ending('senza')
end
print('telefono: torcia e fotocamera')
do
    local function torch(on) W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:torch', on) end) end
    local function view(on) W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:view', 'foto', on) end) end
    local POSA = 'cellphone@/cellphone_text_read_base'
    world({}) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono')
    local ped = 1001
    torch(true) frames(2000) check('torcia a telefono chiuso: lo tiene in mano', propsLeft(), 1) check('nella posa che la base riconosce', S.anims[ped], POSA)
    check('nessuna telecamera', camsLeft(), 0) check('i tasti restano al gioco', #nui().Got.keep, 0) check('visuale lasciata agli altri', #nui().Got.views, 0)
    menu('phone', true) frames(1700) check('aperto con la torcia: schermo in mano', last().pose, 'hand')
    menu(nil) frames(1500) check('richiuso: resta in mano', propsLeft(), 1) check('richiuso: visuale del gioco', S.rendering, -1) check('richiuso: stessa posa', S.anims[ped], POSA)
    torch(false) frames(1500) check('spenta: in tasca', propsLeft(), 0) check('spenta: posa finita', S.anims[ped], nil)
    menu('phone', true) frames(2500) S.nascosti = 0
    W.returns.SetEntityLocallyInvisible = function() S.nascosti = S.nascosti + 1 end
    view(true) frames(100) S.anims[ped] = 'cellphone@self/selfie' frames(4000)
    check('selfie: animazione della base lasciata in pace', S.anims[ped], 'cellphone@self/selfie') check('telefono non davanti all\'obiettivo', S.nascosti > 100)
    S.anims[ped] = nil view(false) frames(3500) check('finita la foto lo riprende', S.anims[ped], POSA) check('e la pagina torna sul telefono', last().pose, 'hand')
    menu(nil) frames(1500) check('chiuso: tutto a posto', propsLeft(), 0) ending('torcia')
end
print('telefono: pollice')
do
    local function mod(what, text) W.on('ench_nui', 1, function(e) e.TriggerEvent('ench_nui:client:mod:telefono', what, text or '') end) end
    for name, thumb in pairs({ centro = false, alto = { V(3, 0.034, -0.02, 0.01), V(3, 0.008, -0.014, 0.034) }, basso = { V(3, 0.038, -0.02, -0.05), V(3, 0.018, -0.013, -0.03) } }) do
        world({ vero = true }) S.thumb = thumb or nil W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) mod('schermo', '1024') frames(3500)
        local t = S.thumb or { V(3, 0.030, -0.022, -0.030), V(3, 0.012, -0.016, -0.004) }
        local n = Vlen or function(v) return math.sqrt(v.x ^ 2 + v.y ^ 2 + v.z ^ 2) end
        local dir = t[2] - t[1] dir = dir * (1 / n(dir))
        local tip0 = t[2] + dir * 0.022
        local e = W.res.nexo_telefono.clients[1]
        local eye = e.Visuale.schermo().occhio
        -- stessa vista del giocatore: punti del dito riportati sul piano dello schermo
        local function seen(p) local q = p - S.off local g = -rad(S.tilt2 * (S.verso or 1)) q = V(3, q.x * math.cos(g) + q.z * math.sin(g), q.y, q.z * math.cos(g) - q.x * math.sin(g)) local y = -(q.y + 0.00395) local k = eye.y / (eye.y - y) return eye.x + (q.x - eye.x) * k, eye.z + (q.z - eye.z) * k end
        local function away(ax, az) local best = 9 for i = 0, 20 do local x, z = seen(tip0 - dir * (0.07 * i / 20)) best = math.min(best, math.sqrt((x - ax) ^ 2 + (z - az) ^ 2)) end return best end
        local px, pz = seen(tip0) local parked = name == 'alto' and 0.03 or 0.005 check(name .. ': a riposo da parte, piu\' in basso che puo\'', pz < parked)
        local before, worst, where, tapped, far, palm, deep, lowest, highest = away(0, 0.02), 9, '', 0, 0, 0, 0, 9, -9
        for r = 0, 4 do for c = 0, 2 do -- le icone della schermata iniziale
            local u, v = 0.19 + 0.31 * c, 0.135 + 0.143 * r
            local ax, az = (u - 0.5) * 0.0668, (0.5 - v) * 0.1388
            mod('mouse', ('m;%d;%d'):format(math.floor(u * 10000), math.floor(v * 10000))) frames(600)
            local d = away(ax, az) if d < worst then worst, where = d, c .. ',' .. r end
            -- l'angolo in basso a destra, che sta nel palmo, e quello a sinistra
            local g = rad(S.tilt2 * (S.verso or 1)) local cx, cz = 0.036 * math.cos(g) - 0.074 * math.sin(g) + S.off.x, -0.074 * math.cos(g) - 0.036 * math.sin(g) + S.off.z
            if cx > 0.036 + 0.0031 or cz < -0.074 - 0.0046 or S.off.z > 0.03 then far = far + 1 end palm = math.max(palm, cx - 0.036) deep = math.max(deep, -0.074 - cz)
            local x1, z1 = seen(tip0) lowest, highest = math.min(lowest, z1), math.max(highest, z1) local d1 = math.sqrt((x1 - ax) ^ 2 + (z1 - az) ^ 2)
            mod('mouse', ('d;%d;%d'):format(math.floor(u * 10000), math.floor(v * 10000))) frames(140)
            local x2, z2 = seen(tip0) if math.sqrt((x2 - x1) ^ 2 + (z2 - z1) ^ 2) > 0.001 or S.off.y ~= 0 then tapped = tapped + 1 end
            mod('mouse', 'u') frames(300)
        end end
        print(('     %s: distanza minima dito-icona %.1f mm (%s), tocchi %d su 15'):format(name, worst * 1000, where, tapped))
        print(('     %s: verso il palmo %.1f mm di lato, %.1f in basso; il pollice va da %.0f a %.0f mm'):format(name, palm * 1000, deep * 1000, lowest * 1000, highest * 1000))
        check(name .. ': nessuna icona coperta', worst > 0.0105) check(name .. ': mai dentro il palmo', far, 0) check(name .. ': al clic il tocco si vede', tapped >= 14)
        frames(4000) px, pz = seen(tip0) check(name .. ': fermo il mouse, torna da parte', pz < parked)
        local m = S.moves frames(500) check(name .. ': fermo non riaggancia', S.moves, m)
        menu(nil) frames(1500) ending('pollice ' .. name)
    end
    -- dove il giocatore vede la X, l'icona in basso e il centro mentre il cursore gira: devono restare fermi
    for _, caso in ipairs({ 'fermo', 'respiro' }) do
        world({ vero = true }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) mod('schermo', '1024') frames(3500)
        local e = W.res.nexo_telefono.clients[1]
        local function vede(x, z)
            local r, at = W.returns.GetFinalRenderedCamRot(), W.returns.GetFinalRenderedCamCoord()
            local f = e.Geo.direction(rad(r.z), rad(r.x)) local rt = V(3, math.cos(rad(r.z)), math.sin(rad(r.z)), 0) local u = e.Geo.cross(rt, f)
            local up = u * math.cos(rad(r.y)) + rt * math.sin(rad(r.y))
            local lens = e.Geo.lens(at, f, W.returns.GetFinalRenderedCamFov(), S.aspect, up)
            local px, py = e.Geo.project(lens, W.returns.GetOffsetFromEntityInWorldCoords(nil, nil, next(S.props), x, -0.00395, z)) return px * 1920, py * 1080
        end
        local punti, massimo, giri = { { 0.026, 0.062 }, { -0.03, -0.06 }, { 0, 0 } }, 0, 0
        local prima = {} for i, q in ipairs(punti) do prima[i] = { vede(q[1], q[2]) } end
        for i = 1, 240 do
            if i % 20 == 1 then mod('mouse', ('%s;%d;%d'):format(i % 40 == 1 and 'm' or 'd', 1500 + (i * 977) % 7000, 1000 + (i * 1733) % 8000)) end
            if caso == 'respiro' then S.tilt = 40 + 0.8 * math.sin(i / 30) end
            frames(16) giri = math.max(giri, math.abs(S.tilt2))
            for k, q in ipairs(punti) do local x, y = vede(q[1], q[2]) massimo = math.max(massimo, math.sqrt((x - prima[k][1]) ^ 2 + (y - prima[k][2]) ^ 2)) end
        end
        print(('     %s: la schermata si sposta al massimo di %.1f pixel, il telefono gira di %.1f gradi'):format(caso, massimo, giri))
        check(caso .. ': pulsanti fermi sotto il cursore', massimo < 2)
        S.speed = 1.5 frames(1500) check(caso .. ': camminando dritto', math.abs(S.tilt2) < 0.1) S.speed = 0 frames(1500)
        S.tilt = 40 frames(500) local x, y = vede(0.026, 0.062) check(caso .. ': tornato fermo, stesso posto', math.sqrt((x - prima[1][1]) ^ 2 + (y - prima[1][2]) ^ 2) < 1.5)
        menu(nil) frames(1500) ending('fermezza ' .. caso)
    end
    -- se il gioco girasse l'oggetto al contrario, il modulo se ne accorge
    world({ vero = true }) S.verso = -1 W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') W.res.nexo_telefono.clients[1].Config.Pollice.gradi = 7.0 menu('phone', true) mod('schermo', '1024') frames(3500)
    for i = 1, 6 do mod('mouse', 'm;8000;' .. (i % 2 * 8000 + 1000)) frames(900) end
    local contrario = S.tilt2 world({ vero = true }) W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') W.res.nexo_telefono.clients[1].Config.Pollice.gradi = 7.0 menu('phone', true) mod('schermo', '1024') frames(3500)
    for i = 1, 6 do mod('mouse', 'm;8000;' .. (i % 2 * 8000 + 1000)) frames(900) end
    print('     gradi', S.tilt2, contrario) check('verso di rotazione riconosciuto', math.abs(S.tilt2) > 1 and math.abs(S.tilt2 + contrario) < 0.1)
    world({ vero = true }) S.thumb = { V(3, 0.5, 0, 0), V(3, 0.6, 0, 0) } W.join(1) W.start('nexo_telefono', M .. 'nexo_telefono') menu('phone', true) mod('schermo', '1024') frames(3500) mod('mouse', 'm;1000;1000') frames(500) check('misura assurda: telefono fermo', S.off.x == 0 and S.off.z == 0) ending('assurdo')
end
print('sporgenza')
world({}) W.join(1) W.start('nexo_sporgenza', M .. 'nexo_sporgenza')
local function key(name) W.commands['client1:' .. name].f(0, {}) end
S.aim = true key('+ench_sporgi_sx') frames(200) check('fuori dall\'Arena: niente', S.anims[1001], nil)
W.on('ench_core', nil, function(e) e.TriggerClientEvent('ench_core:client:mode', 1, 'arena') end) frames(300)
check('Q: sinistra', S.anims[1001], 'weapons@misc@digi_scanner/walk_additive_left') check('flag additiva', S.lastFlag, 306) check('telecamera laterale', S.rendering ~= -1)
check('mirino chiesto alla base', nui().Got.aimCam, true)
do -- il colpo parte dalla visuale di GTA e deve finire sul punto al centro della nostra
    local id = S.rendering
    local cam = S.cams[id]
    local y, p = rad(cam.rot.z), rad(cam.rot.x)
    local dir = V(3, -math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))
    for _, far in ipairs({ 8, 40 }) do
        S.hit = cam.at + dir * far
        frames(100)
        S.hit = cam.at + dir * far
        local from = W.returns.GetGameplayCamCoord()
        local ay, ap = rad(S.aimYaw + S.heading), rad(S.aimPitch)
        local shot = V(3, -math.sin(ay) * math.cos(ap), math.cos(ay) * math.cos(ap), math.sin(ap))
        local to = S.hit - from
        local along = to.x * shot.x + to.y * shot.y + to.z * shot.z
        local miss = to - shot * along
        check('colpi sul mirino a ' .. far .. ' m', math.sqrt(miss.x ^ 2 + miss.y ^ 2 + miss.z ^ 2) < 0.05)
    end
    S.hit = nil
end
key('+ench_sporgi_dx') frames(300) check('Q+E: vince l\'ultimo', S.anims[1001], 'weapons@misc@digi_scanner/walk_additive_right')
key('-ench_sporgi_dx') frames(300) check('lasciata E: torna Q', S.anims[1001], 'weapons@misc@digi_scanner/walk_additive_left')
S.aim = false frames(100) check('senza mira: dritto', S.anims[1001], nil) check('senza mira: visuale del gioco', S.rendering, -1) check('senza telecamere rimaste', camsLeft(), 0)
key('-ench_sporgi_sx') key('ench_riparo') frames(50) check('riparo premuto', S.controls[44] ~= nil)
W.on('nexo_sporgenza', 1, function() W.commands['client1:sporgenza'].f(0, { 'ampia' }) end) S.aim = true key('+ench_sporgi_dx') frames(200) check('piega ampia', S.anims[1001], 'weapons@pistol_1h@gang/walk_additive_right')
W.on('ench_core', nil, function(e) e.TriggerClientEvent('ench_core:client:mode', 1, 'lobby') end) frames(100) check('mirino della base spento', nui().Got.aimCam, false) check('uscito dall\'Arena: tutto fermo', S.anims[1001] == nil and S.rendering == -1) ending('sporgenza')

print(('%d prove riuscite, %d fallite'):format(pass, fail))
os.exit(fail == 0 and 0 or 1)
