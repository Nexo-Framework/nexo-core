Config = {}

Config.lavoro = 'cyber'
Config.raggio = 3.2

-- Punti dentro la Cyber Bar (coordinate della mappa Patoche).
Config.bancone = vector3(334.65, -910.12, 29.26)
Config.frigo = vector3(337.64, -912.16, 29.26)

-- Bibite NEXO 6: id = oggetto in Items.cs, sete, fame e grammi = gli stessi di Items.cs: qui servono solo a mostrarli nel menu.
Config.bevande = {
    { id = 'nexo_lager', nome = 'NEXO Lager', prezzo = 6, sete = 32, grammi = 500, descrizione = 'Birra bionda della casa', descrizione_en = 'House lager' },
    { id = 'nexo_classic', nome = 'NEXO Classic', prezzo = 5, sete = 30, grammi = 500, descrizione = 'Birra classica del bancone', descrizione_en = 'Classic bar beer' },
    { id = 'nexo_ipa', nome = 'NEXO IPA', prezzo = 7, sete = 28, grammi = 500, descrizione = 'IPA luppolata', descrizione_en = 'Hoppy IPA' },
    { id = 'nexo_sunrise', nome = 'NEXO Sunrise', prezzo = 9, sete = 24, grammi = 300, descrizione = 'Cocktail agrumato', descrizione_en = 'Citrus cocktail' },
    { id = 'nexo_power', nome = 'NEXO Power', prezzo = 9, sete = 20, fame = 5, grammi = 350, descrizione = 'Energy mix verde', descrizione_en = 'Green energy mix' },
    { id = 'nexo_ice', nome = 'NEXO Ice', prezzo = 8, sete = 28, grammi = 350, descrizione = 'Cocktail ghiacciato azzurro', descrizione_en = 'Icy blue cocktail' },
    { id = 'nexo_milk', nome = 'NEXO Milk', prezzo = 6, sete = 22, fame = 8, grammi = 350, descrizione = 'Latte dolce', descrizione_en = 'Sweet milk' },
    { id = 'nexo_energy', nome = 'NEXO Energy', prezzo = 8, sete = 15, grammi = 300, descrizione = 'Shooter energetico', descrizione_en = 'Energy shooter' },
    { id = 'nexo_juice', nome = 'NEXO Juice', prezzo = 7, sete = 26, grammi = 350, descrizione = 'Succo di frutta fresco', descrizione_en = 'Fresh fruit juice' },
}

Config.frigoPosti = 30
Config.frigoGrammi = 50000
