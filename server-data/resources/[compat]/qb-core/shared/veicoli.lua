-- VEICOLI (QBCore.Shared.Vehicles): concessionarie e garage li leggono da qui. Una riga per veicolo:
--   modello | nome | marca | prezzo | categoria | tipo (automobile se manca) | negozio (pdm se manca)
-- I veicoli aggiuntivi si scrivono allo stesso modo in fondo.
local LIST = [[
asbo|Asbo|Maxwell|9300|compacts
blista|Blista|Dinka|10500|compacts
brioso|Brioso R/A|Grotti|17900|compacts
issi2|Issi|Weeny|8000|compacts
panto|Panto|Benefactor|8700|compacts
prairie|Prairie|Bollokan|22200|compacts
club|Club|BF|11800|compacts
kanjo|Blista Kanjo|Dinka|14000|compacts
cogcabrio|Cognoscenti Cabrio|Enus|22200|coupes
exemplar|Exemplar|Dewbauchee|26300|coupes
f620|F620|Ocelot|23300|coupes
felon|Felon|Lampadati|22700|coupes
jackal|Jackal|Ocelot|17400|coupes
oracle2|Oracle XS|Ubermacht|21400|coupes
sentinel|Sentinel XS|Ubermacht|20100|coupes
windsor|Windsor|Enus|50900|coupes
zion|Zion|Ubermacht|20500|coupes
asea|Asea|Declasse|7500|sedans
asterope|Asterope|Karin|13400|sedans
cognoscenti|Cognoscenti|Enus|19000|sedans
emperor|Emperor|Albany|9500|sedans
fugitive|Fugitive|Cheval|17900|sedans
glendale|Glendale|Benefactor|8800|sedans
intruder|Intruder|Karin|13600|sedans
premier|Premier|Declasse|9500|sedans
primo|Primo|Albany|10000|sedans
regina|Regina|Dundreary|11200|sedans
schafter2|Schafter|Benefactor|16000|sedans
stanier|Stanier|Vapid|17400|sedans
stratum|Stratum|Zirconium|15500|sedans
superd|Super Diamond|Enus|16400|sedans
surge|Surge|Cheval|17900|sedans
tailgater|Tailgater|Obey|24000|sedans
warrener|Warrener|Vulcar|9300|sedans
washington|Washington|Albany|11200|sedans
baller2|Baller|Gallivanter|26000|suvs
bjxl|BeeJay XL|Karin|17400|suvs
cavalcade2|Cavalcade|Albany|16200|suvs
dubsta|Dubsta|Benefactor|35000|suvs
fq2|FQ 2|Fathom|17200|suvs
granger|Granger|Declasse|28000|suvs
gresley|Gresley|Bravado|20100|suvs
huntley|Huntley S|Enus|19900|suvs
landstalker|Landstalker|Dundreary|14000|suvs
mesa|Mesa|Canis|14000|suvs
patriot|Patriot|Mammoth|18300|suvs
rocoto|Rocoto|Obey|14500|suvs
seminole|Seminole|Canis|17900|suvs
serrano|Serrano|Benefactor|29400|suvs
toros|Toros|Pegassi|35700|suvs
xls|XLS|Benefactor|16400|suvs
blade|Blade|Vapid|19400|muscle
buccaneer|Buccaneer|Albany|19000|muscle
chino|Chino|Vapid|10000|muscle
dominator|Dominator|Vapid|38000|muscle
dukes|Dukes|Imponte|19400|muscle
faction|Faction|Willard|16400|muscle
gauntlet|Gauntlet|Bravado|21600|muscle
hermes|Hermes|Albany|100000|muscle
hotknife|Hotknife|Vapid|44400|muscle
nightshade|Nightshade|Imponte|37500|muscle
phoenix|Phoenix|Imponte|35700|muscle
picador|Picador|Cheval|17900|muscle
ratloader2|Ratloader|Ratloader2|17900|muscle
sabregt|Sabre Turbo|Declasse|18000|muscle
tampa|Tampa|Declasse|19900|muscle
vigero|Vigero|Declasse|26100|muscle
virgo|Virgo|Albany|18800|muscle
voodoo|Voodoo|Declasse|14500|muscle
alpha|Alpha|Albany|31300|sports
banshee|Banshee|Bravado|32400|sports
bestiagts|Bestia GTS|Grotti|25100|sports
buffalo|Buffalo|Bravado|17300|sports
buffalo2|Buffalo S|Bravado|19900|sports
carbonizzare|Carbonizzare|Grotti|64900|sports
comet2|Comet|Pfister|57200|sports
coquette|Coquette|Invetero|61800|sports
elegy2|Elegy RH8|Annis|60000|sports
elegy|Elegy Retro|Annis|61800|sports
feltzer2|Feltzer|Benefactor|46700|sports
furoregt|Furore GT|Lampadati|40300|sports
fusilade|Fusilade|Schyster|24700|sports
futo|Futo|Karin|13000|sports
jester|Jester|Dinka|57900|sports
jugular|Jugular|Ocelot|41000|sports
khamelion|Khamelion|Hijak|44400|sports
kuruma|Kuruma|Karin|45000|sports
massacro|Massacro|Dewbauchee|50900|sports
neon|Neon|Pfister|83700|sports
ninef|9F|Obey|46000|sports
omnis|Omnis|Obey|44400|sports
pariah|Pariah|Ocelot|44400|sports
penumbra|Penumbra|Maibatsu|18800|sports
rapidgt|Rapid GT|Dewbauchee|43000|sports
schwarzer|Schwartzer|Benefactor|29100|sports
sugoi|Sugoi|Dinka|42700|sports
sultan|Sultan|Karin|32000|sports
surano|Surano|Benefactor|41000|sports
verlierer2|Verlierer|Bravado|44500|sports
casco|Casco|Lampadati|47700|sportsclassics
infernus2|Infernus Classic|Pegassi|90600|sportsclassics
jb700|JB 700|Dewbauchee|89200|sportsclassics
manana|Manana|Albany|14400|sportsclassics
monroe|Monroe|Pegassi|52500|sportsclassics
peyote|Peyote|Vapid|19400|sportsclassics
pigalle|Pigalle|Lampadati|45000|sportsclassics
stinger|Stinger|Grotti|50900|sportsclassics
tornado|Tornado|Declasse|18300|sportsclassics
turismo2|Turismo Classic|Grotti|69300|sportsclassics
ztype|Z-Type|Truffade|97300|sportsclassics
adder|Adder|Truffade|100000|super
banshee2|Banshee 900R|Bravado|54100|super
bullet|Bullet|Vapid|54100|super
cheetah|Cheetah|Grotti|82000|super
entityxf|Entity XF|Overflod|72300|super
fmj|FMJ|Vapid|55700|super
infernus|Infernus|Pegassi|87800|super
italigtb|Itali GTB|Progen|69300|super
nero|Nero|Truffade|78000|super
osiris|Osiris|Pegassi|83700|super
pfister811|811|Pfister|83700|super
reaper|Reaper|Pegassi|47700|super
sultanrs|Sultan RS|Karin|39800|super
t20|T20|Progen|100000|super
turismor|Turismo R|Grotti|60300|super
vacca|Vacca|Pegassi|49300|super
voltic|Voltic|Coil|54100|super
zentorno|Zentorno|Pegassi|90000|super
akuma|Akuma|Dinka|10000|motorcycles
bagger|Bagger|Western|14700|motorcycles
bati|Bati 801|Pegassi|12000|motorcycles
carbonrs|Carbon RS|Nagasaki|18800|motorcycles
daemon|Daemon|Western|15000|motorcycles
double|Double T|Dinka|21400|motorcycles
enduro|Enduro|Dinka|10300|motorcycles
faggio2|Faggio|Pegassi|7500|motorcycles
hakuchou|Hakuchou|Shitzu|16400|motorcycles
hexer|Hexer|LCC|16000|motorcycles
pcj|PCJ-600|Shitzu|15500|motorcycles
ruffian|Ruffian|Pegassi|20100|motorcycles
sanchez|Sanchez|Maibatsu|10200|motorcycles
bifta|Bifta|BF|15700|offroad
blazer|Blazer|Nagasaki|11500|offroad
bfinjection|Injection|BF|12400|offroad
dloader|Duneloader|Bravado|15500|offroad
rancherxl|Rancher XL|Declasse|19700|offroad
rebel2|Rebel|Karin|17900|offroad
sandking|Sandking XL|Vapid|20100|offroad
bison|Bison|Bravado|16900|vans
bobcatxl|Bobcat XL|Vapid|14700|vans
burrito3|Burrito|Declasse|9300|vans
gburrito2|Gang Burrito|Declasse|13700|vans
minivan|Minivan|Vapid|11200|vans
paradise|Paradise|Bravado|12400|vans
rumpo|Rumpo|Bravado|12400|vans
speedo|Speedo|Vapid|12900|vans
surfer|Surfer|BF|12400|vans
youga|Youga|Bravado|11800|vans
bmx|BMX|Bike|160|cycles|bike
cruiser|Cruiser|Bike|510|cycles|bike
scorcher|Scorcher|Bike|280|cycles|bike
police|Police|Vapid|0|emergency|automobile|none
police2|Police Buffalo|Bravado|0|emergency|automobile|none
police3|Police Interceptor|Vapid|0|emergency|automobile|none
ambulance|Ambulanza|Brute|0|emergency|automobile|none
dinghy|Dinghy|Nagasaki|35000|boats|boat
seashark|Seashark|Speedophile|25000|boats|boat
speeder|Speeder|Pegassi|325000|boats|boat
frogger|Frogger|Maibatsu|400000|helicopters|heli
maverick|Maverick|Western|380000|helicopters|heli
dodo|Dodo|Mammoth|240000|planes|plane
luxor|Luxor|Buckingham|450000|planes|plane
]]

for line in LIST:gmatch('[^\r\n]+') do
    local f = {}
    for v in (line .. '|'):gmatch('(.-)|') do f[#f + 1] = NX.trim(v) end
    if f[1] and f[1] ~= '' and #f >= 5 then
        local v = { spawncode = f[1], model = f[1], name = f[2], brand = f[3], price = tonumber(f[4]) or 0, category = f[5], type = f[6] or 'automobile', shop = f[7] or 'pdm', hash = joaat(f[1]) }
        QBShared.Vehicles[v.model], QBShared.VehicleHashes[v.hash] = v, v
    end
end

local W = { 'dagger', 'bat', 'bottle', 'crowbar', 'flashlight', 'golfclub', 'hammer', 'hatchet', 'knuckle', 'knife', 'machete', 'switchblade', 'nightstick', 'wrench', 'poolcue', 'unarmed', 'pistol', 'pistol_mk2', 'combatpistol', 'appistol', 'stungun', 'pistol50', 'snspistol', 'heavypistol', 'vintagepistol', 'flaregun', 'revolver', 'microsmg', 'smg', 'assaultsmg', 'combatpdw', 'machinepistol', 'minismg', 'pumpshotgun', 'sawnoffshotgun', 'assaultshotgun', 'bullpupshotgun', 'heavyshotgun', 'dbshotgun', 'assaultrifle', 'carbinerifle', 'advancedrifle', 'specialcarbine', 'bullpuprifle', 'compactrifle', 'mg', 'combatmg', 'gusenberg', 'sniperrifle', 'heavysniper', 'marksmanrifle', 'grenade', 'molotov', 'smokegrenade', 'stickybomb', 'petrolcan', 'fireextinguisher' }
local function ammo(n)
    if n:find('pistol') and n ~= 'machinepistol' or n == 'revolver' then return 'AMMO_PISTOL', NX.t('Pistola', 'Pistol') elseif n:find('smg') or n == 'combatpdw' or n == 'machinepistol' then return 'AMMO_SMG', NX.t('Mitraglietta', 'Submachine Gun')
    elseif n:find('shotgun') then return 'AMMO_SHOTGUN', NX.t('Fucile a pompa', 'Shotgun') elseif n:find('sniper') or n == 'marksmanrifle' then return 'AMMO_SNIPER', NX.t('Precisione', 'Sniper Rifle') elseif n:find('rifle') or n:find('carbine') then return 'AMMO_RIFLE', NX.t('Fucile', 'Assault Rifle')
    elseif n:find('mg$') or n == 'gusenberg' then return 'AMMO_MG', NX.t('Mitragliatrice', 'Light Machine Gun') end
    return nil, NX.t('Mischia', 'Melee')
end
for _, n in ipairs(W) do
    local a, t = ammo(n)
    QBShared.Weapons[joaat('weapon_' .. n)] = { name = 'weapon_' .. n, label = (n:gsub('^%l', string.upper):gsub('_', ' ')), weapontype = t, ammotype = a, damagereason = NX.t('Colpito', 'Shot') }
end
