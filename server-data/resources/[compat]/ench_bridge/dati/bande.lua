-- BANDE, nel formato di QBCore (shared/gangs.lua). 'none' = nessuna banda: non toglierla.
-- T('italiano', 'inglese') sceglie il testo secondo ench_lang; un testo semplice tra apici va bene lo stesso.
-- EN: gangs, in the QBCore format (shared/gangs.lua). 'none' = no gang: do not remove it. T('italian', 'english') follows ench_lang; plain text works too.
return {
    ['none'] = { label = T('Nessuna banda', 'No gang'), grades = { ['0'] = { name = T('Nessun grado', 'No grade') } } },
    ['ballas'] = { label = 'Ballas', grades = { ['0'] = { name = T('Recluta', 'Recruit') }, ['1'] = { name = T('Esecutore', 'Enforcer') }, ['2'] = { name = T('Vice', 'Underboss') }, ['3'] = { name = T('Capo', 'Boss'), isboss = true } } },
    ['families'] = { label = 'Families', grades = { ['0'] = { name = T('Recluta', 'Recruit') }, ['1'] = { name = T('Esecutore', 'Enforcer') }, ['2'] = { name = T('Vice', 'Underboss') }, ['3'] = { name = T('Capo', 'Boss'), isboss = true } } },
    ['vagos'] = { label = 'Vagos', grades = { ['0'] = { name = T('Recluta', 'Recruit') }, ['1'] = { name = T('Esecutore', 'Enforcer') }, ['2'] = { name = T('Vice', 'Underboss') }, ['3'] = { name = T('Capo', 'Boss'), isboss = true } } },
}
