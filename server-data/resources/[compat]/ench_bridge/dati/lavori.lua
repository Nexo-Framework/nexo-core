-- LAVORI CHE GLI SCRIPT SI ASPETTANO DI TROVARE (polizia, ambulanza...).
-- Il formato e' quello di QBCore: quando uno script ti chiede di aggiungere un lavoro in shared/jobs.lua, incollalo qui.
-- Chi usa script ESX puo' anche importare il loro file SQL: i lavori nelle tabelle jobs e job_grades vengono letti da soli.
-- I lavori di NEXO (ench_jobs/config/lavori.cfg) ci sono gia': non serve riscriverli.
--   type         'leo' = polizia, 'ems' = medici: molti script cercano il tipo, non il nome
--   isboss       true sull'ultimo grado
--   payment      paga ogni 10 minuti di turno, in banca
--   T('italiano', 'inglese')  sceglie il testo secondo ench_lang; un testo semplice tra apici va bene lo stesso
-- EN: JOBS THAT SCRIPTS EXPECT TO FIND (police, ambulance...), in the QBCore format: paste here what a script asks you to add to shared/jobs.lua.
-- ESX scripts: import their SQL file, the jobs and job_grades tables are read automatically. NEXO jobs (ench_jobs/config/lavori.cfg) are already included.
--   type = 'leo' for police, 'ems' for medics; isboss = true on the last grade; payment = salary every 10 minutes on duty, paid to the bank
--   alias = NEXO name -> name used by scripts; tipi = type of the NEXO jobs; lavori = the job list
return {
    -- Nome dentro NEXO = nome con cui lo cercano gli script.
    alias = { medico = 'ambulance', meccanico = 'mechanic' },
    -- Tipo dei lavori di NEXO, per gli script che lo controllano.
    tipi = { medico = 'ems', meccanico = 'mechanic' },

    lavori = {
        ['police'] = {
            label = T('Polizia', 'Police'), type = 'leo', defaultDuty = true, offDutyPay = false,
            grades = {
                ['0'] = { name = T('Recluta', 'Recruit'), payment = 110 },
                ['1'] = { name = T('Agente', 'Officer'), payment = 125 },
                ['2'] = { name = T('Sergente', 'Sergeant'), payment = 140 },
                ['3'] = { name = T('Tenente', 'Lieutenant'), payment = 160 },
                ['4'] = { name = T('Capo', 'Chief'), payment = 180, isboss = true },
            },
        },
    },
}
