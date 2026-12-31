-- Gli schermi della Cyber Bar. Per cambiare modalita' a uno schermo basta scambiare "modo" tra due righe.
-- TV: il numero e' quello del modello nella mappa (nexo_tv_1 ... nexo_tv_4), che trasmette sul suo schermo. Computer: angoli = alto sinistra, alto destra, basso destra, basso sinistra, visti da chi guarda. Vengono dalla posizione dei modelli nella mappa.
-- EN: Cyber Bar screens. Swap "modo" between two rows to move a mode. TVs: model number (own render target). PCs: corners top left, top right, bottom right, bottom left.
Schermi = {
    { modo = 'rpfull', tv = 1, fronte = vector2(-1.0, 0.0), centro = vector3(347.046, -928.646, 30.205) },
    { modo = 'rpsemi', tv = 2, fronte = vector2(-1.0, 0.0), centro = vector3(347.074, -920.093, 30.208) },
    { modo = 'arena', tv = 3, fronte = vector2(-1.0, 0.0), centro = vector3(347.074, -915.926, 30.208) },
    { modo = 'rush', tv = 4, fronte = vector2(-1.0, 0.0), centro = vector3(347.074, -909.658, 30.208) },
    { modo = 'gungame', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(324.873, -903.143, 29.690), vector3(325.773, -903.174, 29.690), vector3(325.773, -903.174, 29.240), vector3(324.873, -903.143, 29.240) } },
    { modo = 'duello', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(326.558, -903.202, 29.690), vector3(327.458, -903.233, 29.690), vector3(327.458, -903.233, 29.240), vector3(326.558, -903.202, 29.240) } },
    { modo = 'gangwar', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(328.260, -903.206, 29.690), vector3(329.160, -903.237, 29.690), vector3(329.160, -903.237, 29.240), vector3(328.260, -903.206, 29.240) } },
    { modo = 'battleroyale', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(329.867, -903.221, 29.690), vector3(330.767, -903.252, 29.690), vector3(330.767, -903.252, 29.240), vector3(329.867, -903.221, 29.240) } },
    { modo = 'extraction', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(331.578, -903.224, 29.690), vector3(332.478, -903.255, 29.690), vector3(332.478, -903.255, 29.240), vector3(331.578, -903.224, 29.240) } },
    { modo = 'survival', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(337.107, -901.993, 29.690), vector3(338.007, -902.024, 29.690), vector3(338.007, -902.024, 29.240), vector3(337.107, -901.993, 29.240) } },
    { modo = 'aimlab', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(338.742, -901.946, 29.690), vector3(339.642, -901.977, 29.690), vector3(339.642, -901.977, 29.240), vector3(338.742, -901.946, 29.240) } },
    { modo = 'drift', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(340.509, -902.008, 29.690), vector3(341.409, -902.039, 29.690), vector3(341.409, -902.039, 29.240), vector3(340.509, -902.008, 29.240) } },
    { modo = 'ipower', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(342.130, -901.984, 29.690), vector3(343.030, -902.015, 29.690), vector3(343.030, -902.015, 29.240), vector3(342.130, -901.984, 29.240) } },
    { modo = 'sport', fronte = vector2(-0.0348, -0.9994), angoli = { vector3(343.802, -902.007, 29.690), vector3(344.702, -902.038, 29.690), vector3(344.702, -902.038, 29.240), vector3(343.802, -902.007, 29.240) } },
    { modo = 'gta1', fronte = vector2(0.9994, -0.0350), angoli = { vector3(323.076, -927.703, 29.622), vector3(323.108, -926.804, 29.622), vector3(323.108, -926.804, 29.172), vector3(323.076, -927.703, 29.172) } },
    -- Cabinato arcade "Radlands Revenge" (ch_prop_arcade_gun_01a) nella sala giochi: due schermi affiancati, raggiungibili in piedi.
    -- Visti da chi guarda: PvP Squadre a sinistra, PvP Mappe a destra. Pagina 4:3 dedicata (web/schermi ?pagina=arcade).
    -- Il cabinato e' in 323.398, -918.348, 28.245 (direzione 90): gli angoli sono quelli dei vetri veri, modelli ch_prop_arcade_gun_01a_screen_p1 e _p2.
    { modo = 'pvpsquadre', pagina = 'arcade', usa = 2.4, fronte = vector2(1.0, 0.0), angoli = { vector3(322.678, -919.243, 29.940), vector3(322.678, -918.401, 29.940), vector3(322.678, -918.401, 29.277), vector3(322.678, -919.243, 29.277) } },
    { modo = 'pvp', pagina = 'arcade', usa = 2.4, fronte = vector2(1.0, 0.0), angoli = { vector3(322.678, -918.295, 29.940), vector3(322.678, -917.453, 29.940), vector3(322.678, -917.453, 29.277), vector3(322.678, -918.295, 29.277) } },
}
