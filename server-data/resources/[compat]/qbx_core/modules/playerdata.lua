-- client_script '@qbx_core/modules/playerdata.lua': tiene QBX.PlayerData sempre aggiornato nello script che lo include.
QBX = QBX or {}
QBX.PlayerData = exports.qbx_core:GetPlayerData() or {}
RegisterNetEvent('QBCore:Player:SetPlayerData', function(d) QBX.PlayerData = d end)
RegisterNetEvent('QBCore:Client:OnPlayerUnload', function() QBX.PlayerData = {} end)
