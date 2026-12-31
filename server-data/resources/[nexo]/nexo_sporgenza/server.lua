if GetResourceState('ench_sporgenza') == 'started' then
    print(GetConvar('ench_lang', 'it') == 'en'
        and '^3nexo_sporgenza is OFF: the old ench_sporgenza is still running. Remove its "ensure" line and restart the server.^7'
        or '^3nexo_sporgenza e\' SPENTO: la vecchia ench_sporgenza e\' ancora avviata. Togli la sua riga "ensure" e riavvia il server.^7')
end
