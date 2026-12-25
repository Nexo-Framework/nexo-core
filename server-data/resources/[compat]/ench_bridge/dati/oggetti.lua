-- OGGETTI PER L'INVENTARIO DI NEXO.
-- Quando uno script ti chiede di aggiungere oggetti, incolla qui le righe cosi' come sono: va bene sia il formato
-- di QBCore (shared/items.lua) sia quello di ox_inventory (data/items.lua). Gli oggetti delle tabelle ESX ("items") si leggono da soli.
-- Se usi un altro inventario (Quasar, ox...) gli oggetti vanno aggiunti la', secondo le sue istruzioni.
--   In piu', solo qui:  food = 25, water = 30  -> si mangia o si beve senza bisogno di altri script
--   T('italiano', 'inglese')  sceglie il testo secondo ench_lang; un testo semplice tra apici va bene lo stesso
-- EN: ITEMS FOR THE NEXO INVENTORY. Paste here the lines a script asks you to add, in the QBCore (shared/items.lua) or ox_inventory (data/items.lua) format.
-- Items from ESX tables are read automatically. With another inventory (Quasar, ox...) add items there. Only here: food = 25, water = 30 makes an item edible.
return {
    ['water_bottle'] = { label = T('Bottiglia d\'acqua', 'Water bottle'), weight = 500, water = 35, description = T('Toglie la sete.', 'Quenches thirst.') },
    ['sandwich'] = { label = 'Sandwich', weight = 200, food = 30, description = T('Toglie la fame.', 'Satisfies hunger.') },
    ['lockpick'] = { label = T('Grimaldello', 'Lockpick'), weight = 160, description = T('Per aprire le serrature.', 'Opens locks.') },
    ['radio'] = { label = 'Radio', weight = 500, unique = true, description = T('Per parlare con i colleghi.', 'For talking to colleagues.') },
    ['handcuffs'] = { label = T('Manette', 'Handcuffs'), weight = 100, description = '' },
    ['id_card'] = { label = T('Carta d\'identità', 'ID card'), weight = 0, unique = true, description = '' },
    ['driver_license'] = { label = T('Patente', 'Driver license'), weight = 0, unique = true, description = '' },
    ['markedbills'] = { label = T('Soldi segnati', 'Marked money'), weight = 1000, unique = true, description = '' },
}
