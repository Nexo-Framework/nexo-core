-- Copre la livrea di serie con quella Nexo 6, solo per i mezzi vicini e solo nelle gare; fuori rimette tutto com'era.
-- EN: swaps the stock livery texture for the Nexo 6 one while racing, and puts it back afterwards.
local TXD = 'nexo_livree'
local perModello, messe, dipinti = {}, {}, {}
for _, m in ipairs(Config.Mezzi) do perModello[GetHashKey(m.modello)] = m end

-- Ogni mezzo ha due archivi di texture: quello normale e, da vicino, quello dettagliato (+hi).
local function archivi(m) return { m.modello, m.modello .. '+hi' } end

local function copri(m)
    for _, a in ipairs(archivi(m)) do
        -- AddReplaceTexture non fa niente se la texture del gioco non e' in memoria: si ripete finche' il mezzo e' vicino.
        if HasStreamedTextureDictLoaded(a) then
            for _, t in ipairs(m.al_posto_di) do AddReplaceTexture(a, t, TXD, m.disegno) end
        else
            RequestStreamedTextureDict(a, false)
        end
    end
    messe[m.modello] = m
end

local function scopri(m)
    for _, a in ipairs(archivi(m)) do
        for _, t in ipairs(m.al_posto_di) do RemoveReplaceTexture(a, t) end
        SetStreamedTextureDictAsNoLongerNeeded(a)
    end
    messe[m.modello] = nil
end

local function togliTutto()
    for _, m in pairs(messe) do scopri(m) end
    dipinti = {}
    SetStreamedTextureDictAsNoLongerNeeded(TXD)
end

AddEventHandler('onClientResourceStop', function(nome) if nome == GetCurrentResourceName() then togliTutto() end end)

CreateThread(function()
    local accese = false
    while true do
        if Config.Modi[LocalPlayer.state.gamemode or 'lobby'] then
            accese = true
            if not HasStreamedTextureDictLoaded(TXD) then
                RequestStreamedTextureDict(TXD, false)
                Wait(100)
            else
                local presenti, vivi = {}, {}
                for _, v in ipairs(GetGamePool('CVehicle')) do
                    local m = perModello[GetEntityModel(v)]
                    if m then
                        presenti[m.modello] = m
                        vivi[v] = true
                        if not dipinti[v] and NetworkHasControlOfEntity(v) then
                            local c = Config.Vernice
                            SetVehicleCustomPrimaryColour(v, c[1], c[2], c[3])
                            dipinti[v] = true
                        end
                    end
                end
                for v in pairs(dipinti) do if not vivi[v] then dipinti[v] = nil end end
                for _, m in pairs(presenti) do copri(m) end
                for nome, m in pairs(messe) do if not presenti[nome] then scopri(m) end end
                Wait(1000)
            end
        else
            if accese then accese = false togliTutto() end
            Wait(1000)
        end
    end
end)
