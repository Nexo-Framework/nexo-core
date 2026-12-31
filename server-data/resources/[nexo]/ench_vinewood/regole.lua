-- Regole dell'insegna, uguali per server e client: cio' che non torna viene riportato a un valore valido o rifiutato.
Regole = {
    massimo = 8,
    immagini = { 'lobby', 'rpfull', 'rpsemi', 'arena', 'gangwar', 'drift', 'gungame', 'battleroyale', 'survival', 'duello', 'sport', 'ipower', 'extraction', 'aimlab', 'rush', 'gta1' },
}

local note = {}
for _, nome in ipairs(Regole.immagini) do note[nome] = true end

function Regole.base()
    return { text = 'VINEWOOD', color = '#FFFFFF', mode = 'color', images = { 'lobby', 'arena', 'drift', 'sport' }, video = '', speed = 60 }
end

-- Video: link https oppure nome di un file in media/.
local function video(v)
    if type(v) ~= 'string' then return '' end
    v = v:match('^%s*(.-)%s*$')
    if v == '' then return '' end
    if #v > 400 or v:find('[%s%c"\'<>]') then return nil end
    if v:lower():find('^https://') then return v end
    if v:find('^[%w._%-]+$') and not v:find('%.%.') then
        local tipo = v:lower():match('%.(%w+)$')
        if tipo == 'mp4' or tipo == 'webm' then return v end
    end
    return nil
end

-- Ritorna i valori puliti, oppure nil e il motivo. prova = vero: durante l'anteprima il testo puo' essere vuoto.
function Regole.pulisci(dati, prova)
    if type(dati) ~= 'table' then return nil, 'Valori non validi' end
    local testo = tostring(dati.text or ''):upper():gsub('[^A-Z ]', ''):sub(1, Regole.massimo)
    if not prova and not testo:find('%u') then return nil, 'Scrivi almeno una lettera' end
    local colore = tostring(dati.color or ''):upper()
    if not colore:find('^#%x%x%x%x%x%x$') then colore = '#FFFFFF' end
    local modo = dati.mode
    if modo ~= 'images' and modo ~= 'video' then modo = 'color' end
    local immagini, viste = {}, {}
    if type(dati.images) == 'table' then
        for _, nome in ipairs(dati.images) do
            if type(nome) == 'string' and note[nome] and not viste[nome] then
                viste[nome] = true
                immagini[#immagini + 1] = nome
            end
        end
    end
    if modo == 'images' and #immagini == 0 and not prova then return nil, "Scegli almeno un'immagine" end
    local film = video(dati.video)
    if film == nil or (modo == 'video' and film == '' and not prova) then return nil, 'Video non valido: link https oppure un file .mp4 o .webm in media/' end
    local passo = math.floor(tonumber(dati.speed) or 60)
    return { text = testo, color = colore, mode = modo, images = immagini, video = film, speed = math.max(10, math.min(200, passo)) }
end
