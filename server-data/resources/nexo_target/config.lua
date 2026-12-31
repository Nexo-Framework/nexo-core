-- Nexo Target: valori comuni a tutti i punti. Ogni punto puo' cambiare vedi, usa, mira e colore quando viene registrato.
-- Dopo una modifica: restart nexo_target nella finestra del server (nessuno viene scollegato).
-- EN: defaults for every point; each point can override vedi (see), usa (use), mira (aim) and colore (colour).
Target = {
    colore = '#00f0ff',  -- colore della scheda quando il punto non ne ha uno
    vedi = 7.0,          -- metri entro cui compare il pallino
    usa = 2.2,           -- metri entro cui si puo' selezionare
    alto = 2.2,          -- differenza di altezza massima
    mira = 0.30,         -- quanto vicino al centro dello schermo va inquadrato (1 = tutta l'altezza dello schermo)
    addosso = 0.9,       -- sotto questi metri si seleziona anche senza inquadrarlo
    tasto = 51,          -- INPUT_CONTEXT: E sulla tastiera, freccia destra sul controller
    pausa = 600,         -- ms tra un uso e il successivo
    punto = 48,          -- gemma 3D con il suo alone, in pixel su uno schermo alto 1080 (la gemma e' circa meta')
    anello = 58,         -- anelli attorno al punto selezionato
    onda = 2.5,          -- di quanti pixel sale e scende
}
