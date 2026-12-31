import { tr } from './i18n';

/**
 * Tatuaggi del gioco: il numero e' il posto nell'elenco, lo stesso di src/Logic/Tattoos.cs. Mai spostare o togliere una riga.
 * [raccolta, [nome, zona, corpi]]: zona = posto in TATTOO_ZONES, corpi = 1 uomo, 2 donna, 3 tutti e due.
 * I nomi sono quelli del gioco e restano in inglese.
 */
const DATA: [string, [string, number, number][]][] = [
  ["Air Races", [
    ["Turbulence", 0, 3], ["Pilot Skull", 0, 3], ["Winged Bombshell", 0, 3], ["Toxic Trails", 2, 3], ["Balloon Pioneer", 0, 3],
    ["Parachute Belle", 0, 3], ["Bombs Away", 0, 3], ["Eagle Eyes", 0, 3],
  ]],
  ["Beach", [
    ["Ship Arms", 0, 1], ["Tribal Hammerhead", 0, 1], ["Tribal Shark", 0, 1], ["Pirate Skull", 1, 1], ["Surf LS", 1, 1], ["Shark", 1, 1],
    ["Tribal Star", 4, 1], ["Tribal Tiki Tower", 5, 1], ["Tribal Sun", 3, 1], ["Tiki Tower", 2, 1], ["Mermaid L.S.", 2, 1], ["Little Fish", 1, 1],
    ["Surfs Up", 1, 1], ["Vespucci Beauty", 3, 1], ["Swordfish", 0, 1], ["Wheel", 0, 1], ["Rock Solid", 0, 2], ["Hibiscus Flower Duo", 0, 2],
    ["Shrimp", 0, 2], ["Anchor", 0, 2], ["Anchor", 0, 2], ["Los Santos Wreath", 0, 2], ["Love Dagger", 0, 2], ["School of Fish", 5, 2],
    ["Tribal Fish", 3, 2], ["Tribal Butterfly", 1, 2], ["Sea Horses", 0, 2], ["Catfish", 0, 2], ["Swallow", 0, 2], ["Hibiscus Flower", 0, 2],
    ["Dolphin", 0, 2], ["Tribal Flower", 2, 2], ["Parrot", 2, 2],
  ]],
  ["Biker", [
    ["Demon Rider", 0, 3], ["Both Barrels", 0, 3], ["Rose Tribute", 4, 3], ["Web Rider", 0, 3], ["Dragon's Fury", 5, 3], ["Made In America", 0, 3],
    ["Chopper Freedom", 0, 3], ["Swooping Eagle", 3, 3], ["Freedom Wheels", 0, 3], ["Morbid Arachnid", 1, 3], ["Skull Of Taurus", 0, 3],
    ["R.I.P. My Brothers", 0, 3], ["Urban Stunter", 2, 3], ["Demon Crossbones", 0, 3], ["Lady Mortality", 3, 3], ["Ride or Die", 4, 3],
    ["Macabre Tree", 2, 3], ["Clawed Beast", 0, 3], ["Skeletal Chopper", 0, 3], ["Gruesome Talons", 0, 3], ["Cranial Rose", 2, 3],
    ["Flaming Reaper", 0, 3], ["Western Insignia", 5, 3], ["Western MC", 0, 3], ["Live to Ride", 2, 3], ["Good Luck", 2, 3],
    ["American Dream", 0, 3], ["Bad Luck", 4, 3], ["Dusk Rider", 5, 3], ["Bone Wrench", 0, 3], ["Brothers For Life", 0, 3], ["Gear Head", 0, 3],
    ["Western Eagle", 0, 3], ["Eagle Emblem", 3, 3], ["Brotherhood of Bikes", 0, 3], ["Chain Fist", 2, 3], ["Engulfed Skull", 4, 3],
    ["Scorched Soul", 4, 3], ["FTW", 1, 3], ["Gas Guzzler", 0, 3], ["American Made", 5, 3], ["No Regrets", 0, 3], ["Grim Rider", 3, 3],
    ["Ride Forever", 0, 3], ["Ride Free", 4, 3], ["Ride Hard Die Fast", 2, 3], ["Skull Chain", 3, 3], ["Snake Bike", 3, 3], ["STFU", 5, 3],
    ["These Colors Don't Run", 3, 3], ["Unforgiven", 0, 3], ["Western Stylized", 1, 3], ["Biker Mount", 0, 3], ["Muffler Helmet", 2, 3],
    ["Mum", 3, 3], ["Poison Scorpion", 2, 3], ["Bone Cruiser", 4, 3], ["Laughing Skull", 4, 3], ["Reaper Vulture", 0, 3], ["Faggio", 0, 3],
    ["We Are The Mods!", 0, 3],
  ]],
  ["Business", [
    ["Cash is King", 1, 1], ["Bold Dollar Sign", 1, 1], ["Script Dollar Sign", 1, 1], ["$100", 1, 1], ["$100 Bill", 2, 1], ["All-Seeing Eye", 2, 1],
    ["Dollar Skull", 3, 1], ["Green", 3, 1], ["Refined Hustler", 0, 1], ["Rich", 0, 1], ["$$$", 0, 1], ["Makin' Paper", 0, 1], ["High Roller", 0, 2],
    ["Makin' Money", 0, 2], ["Love Money", 0, 2], ["Diamond Back", 0, 2], ["Santo Capra Logo", 0, 2], ["Money Bag", 0, 2], ["Respect", 0, 2],
    ["Gold Digger", 0, 2], ["Val-de-Grace Logo", 1, 2], ["Money Rose", 1, 2], ["Dollar Sign", 3, 2], ["Greed is Good", 2, 2], ["Single", 4, 2],
    ["Diamond Crown", 5, 2],
  ]],
  ["Natale 2017", [
    ["Thor & Goblin", 0, 3], ["Viking Warrior", 2, 3], ["Kabuto", 0, 3], ["Native Warrior", 0, 3], ["Tiger & Mask", 2, 3], ["Ghost Dragon", 0, 3],
    ["Medusa", 3, 3], ["Spartan Combat", 2, 3], ["Spartan Warrior", 0, 3], ["Norse Rune", 0, 3], ["Spartan Shield", 0, 3], ["Weathered Skull", 0, 3],
    ["Tiger Headdress", 3, 3], ["Katana", 2, 3], ["Celtic Band", 3, 3], ["Samurai Combat", 0, 3], ["Odin & Raven", 0, 3], ["Feather Sleeve", 3, 3],
    ["Muscle Tear", 3, 3], ["Strike Force", 0, 3], ["Medusa's Gaze", 0, 3], ["Spartan & Lion", 0, 3], ["Spartan & Horse", 0, 3],
    ["Samurai Tallship", 3, 3], ["Dragon Slayer", 0, 3], ["Winged Serpent", 2, 3], ["Spartan Skull", 0, 3], ["Molon Labe", 0, 3],
    ["Spartan Mural", 3, 3], ["Cerberus", 2, 3],
  ]],
  ["Natale 2018", [
    ["???", 0, 3],
  ]],
  ["Natale 2", [
    ["Skull Rider", 2, 3], ["Spider Outline", 4, 3], ["Spider Color", 4, 3], ["Snake Outline", 3, 3], ["Snake Shaded", 3, 3], ["Carp Outline", 0, 3],
    ["Carp Shaded", 0, 3], ["Los Muertos", 1, 3], ["Death Before Dishonor", 3, 3], ["Time To Die", 0, 3], ["Electric Snake", 2, 3],
    ["Roaring Tiger", 0, 3], ["8 Ball Skull", 2, 3], ["Lizard", 0, 3], ["Floral Dagger", 5, 3], ["Japanese Warrior", 0, 3],
    ["Loose Lips Outline", 0, 3], ["Loose Lips Color", 0, 3], ["Royal Dagger Outline", 0, 3], ["Royal Dagger Color", 0, 3],
    ["Time's Up Outline", 2, 3], ["Time's Up Color", 2, 3], ["You're Next Outline", 3, 3], ["You're Next Color", 3, 3], ["Snake Head Outline", 1, 3],
    ["Snake Head Color", 1, 3], ["Fuck Luck Outline", 3, 3], ["Fuck Luck Color", 3, 3], ["Executioner", 0, 3], ["Beautiful Death", 1, 3],
  ]],
  ["Gunrunning", [
    ["Bullet Proof", 0, 3], ["Crossed Weapons", 0, 3], ["Grenade", 3, 3], ["Lock & Load", 1, 3], ["Sidearm", 2, 3], ["Patriot Skull", 4, 3],
    ["Combat Skull", 5, 3], ["Stylized Tiger", 4, 3], ["Bandolier", 2, 3], ["Butterfly Knife", 0, 3], ["Cash Money", 0, 3], ["Death Skull", 4, 3],
    ["Dollar Daggers", 0, 3], ["Wolf Insignia", 0, 3], ["Backstabber", 0, 3], ["Spiked Skull", 2, 3], ["Blood Money", 2, 3], ["Dog Tags", 0, 3],
    ["Dual Wield Skull", 0, 3], ["Pistol Wings", 0, 3], ["Crowned Weapons", 0, 3], ["Have a Nice Day", 3, 3], ["Explosive Heart", 0, 3],
    ["Rose Revolver", 4, 3], ["Combat Reaper", 3, 3], ["Praying Skull", 2, 3], ["Restless Skull", 5, 3], ["Serpent Revolver", 2, 3],
    ["Micro SMG Chain", 0, 3], ["Win Some Lose Some", 0, 3], ["Pistol Ace", 5, 3],
  ]],
  ["Colpo 3", [
    ["Five Stars", 1, 3], ["Ace of Spades", 1, 3], ["Animal", 1, 3], ["Assault Rifle", 1, 3], ["Bandage", 1, 3], ["Spades", 1, 3], ["Crowned", 1, 3],
    ["Two Horns", 1, 3], ["Ice Cream", 1, 3], ["Knifed", 1, 3], ["Green Leaf", 1, 3], ["Lipstick Kiss", 1, 3], ["Razor Pop", 1, 3],
    ["LS Star", 1, 3], ["LS Wings", 1, 3], ["On/Off", 1, 3], ["Sleepy", 1, 3], ["Space Monkey", 1, 3], ["Stitches", 1, 3], ["Teddy Bear", 1, 3],
    ["UFO", 1, 3], ["Wanted", 1, 3], ["Thog's Sword", 1, 3], ["Bigfoot", 0, 3], ["Mount Chiliad", 0, 3], ["Davis", 0, 3], ["Dignity", 0, 3],
    ["Epsilon", 0, 3], ["Bananas Gone Bad", 0, 3], ["Fatal Incursion", 0, 3], ["Howitzer", 0, 3], ["Kifflom", 5, 3], ["Love Fist", 4, 3],
    ["LS City", 0, 3], ["LS Monogram", 3, 3], ["LS Panic", 0, 3], ["LS Shield", 0, 3], ["Ladybug", 0, 3], ["Robot Bubblegum", 0, 3],
    ["Space Rangers", 0, 3], ["Tiger Heart", 2, 3], ["Mighty Thog", 2, 3], ["Hearts", 1, 3], ["Diamonds", 1, 3], ["Clubs", 1, 3],
  ]],
  ["Hipster", [
    ["Crossed Arrows", 0, 3], ["Single Arrow", 3, 3], ["Chemistry", 0, 3], ["Diamond Sparkle", 2, 3], ["Bone", 3, 3], ["Beautiful Eye", 1, 3],
    ["Feather Birds", 0, 3], ["Bricks", 2, 3], ["Cube", 3, 3], ["Squares", 4, 3], ["Horseshoe", 3, 3], ["Infinity", 0, 3], ["Antlers", 0, 3],
    ["Boombox", 0, 3], ["Spray Can", 3, 3], ["Mustache", 2, 3], ["Lightning Bolt", 2, 3], ["Eye Triangle", 3, 3], ["Origami", 3, 3], ["Charm", 4, 3],
    ["Geo Pattern", 3, 3], ["Geo Fox", 1, 3], ["Pencil", 3, 3], ["Smiley", 3, 3], ["Pyramid", 0, 3], ["Watch Your Step", 0, 3], ["Pizza", 2, 3],
    ["Padlock", 2, 3], ["Thorny Rose", 2, 3], ["Sad", 0, 3], ["Shark Fin", 0, 3], ["Skateboard", 0, 3], ["Paper Plane", 0, 3], ["Stag", 0, 3],
    ["Stop", 2, 3], ["Sewn Heart", 0, 3], ["Shapes", 3, 3], ["Sunrise", 2, 3], ["Grub", 5, 3], ["Sleeve", 2, 3], ["Black Anchor", 4, 3],
    ["Tooth", 0, 3], ["Sparkplug", 5, 3], ["Triangle White", 2, 3], ["Triangle Black", 3, 3], ["Mesh Band", 3, 3], ["Triangles", 0, 3],
    ["Cassette", 0, 3], ["Peace", 2, 3],
  ]],
  ["Import/Export", [
    ["Block Back", 0, 3], ["Power Plant", 0, 3], ["Tuned to Death", 0, 3], ["Mechanical Sleeve", 3, 3], ["Piston Sleeve", 2, 3], ["Dialed In", 3, 3],
    ["Engulfed Block", 3, 3], ["Drive Forever", 3, 3], ["Scarlett", 2, 3], ["Serpents of Destruction", 0, 3], ["Take the Wheel", 0, 3],
    ["Talk Shit Get Hit", 0, 3],
  ]],
  ["Lowrider 2", [
    ["SA Assault", 0, 3], ["Lady Vamp", 3, 3], ["Love Hustle", 2, 3], ["Love the Game", 0, 3], ["Lady Liberty", 0, 3], ["Royal Kiss", 0, 3],
    ["Two Face", 0, 3], ["Skeleton Party", 2, 3], ["Death Behind", 0, 3], ["My Crazy Life", 2, 3], ["Loving Los Muertos", 3, 3],
    ["Death Us Do Part", 4, 3], ["San Andreas Prayer", 5, 3], ["Dead Pretty", 0, 3], ["Reign Over", 0, 3], ["Black Tears", 3, 3],
  ]],
  ["Lowrider", [
    ["King Fight", 0, 3], ["Holy Mary", 0, 3], ["Gun Mic", 0, 3], ["No Evil", 2, 3], ["LS Serpent", 4, 3], ["Amazon", 0, 3], ["Bad Angel", 0, 3],
    ["Love Gamble", 0, 3], ["Love is Blind", 0, 3], ["Seductress", 3, 3], ["Ink Me", 5, 3], ["Presidents", 4, 3], ["Sad Angel", 0, 3],
    ["Dance of Hearts", 5, 3], ["Royal Takeover", 0, 3], ["Los Santos Life", 2, 3], ["City Sorrow", 2, 3],
  ]],
  ["Luxe 2", [
    ["The Howler", 0, 3], ["Fatal Dagger", 2, 3], ["Intrometric", 3, 3], ["Cross of Roses", 4, 3], ["Geometric Galaxy", 0, 3],
    ["Egyptian Mural", 2, 3], ["Heavenly Deity", 3, 3], ["Divine Goddess", 2, 3], ["Cloaked Angel", 0, 3], ["Starmetric", 5, 3],
    ["Reaper Sway", 0, 3], ["Floral Print", 3, 3], ["Cobra Dawn", 0, 3], ["Python Skull", 2, 3], ["Geometric Design", 0, 3],
    ["Geometric Design", 3, 3], ["Geometric Design", 2, 3],
  ]],
  ["Luxe", [
    ["Serpent of Death", 4, 3], ["Elaborate Los Muertos", 5, 3], ["Abstract Skull", 0, 3], ["Floral Raven", 3, 3], ["Adorned Wolf", 0, 3],
    ["Eye of the Griffin", 0, 3], ["Flying Eye", 0, 3], ["Floral Symmetry", 2, 3], ["Mermaid Harpist", 3, 3], ["Ancient Queen", 0, 3],
    ["Smoking Sisters", 0, 3], ["Geisha Bloom", 3, 3], ["Archangel & Mary", 2, 3], ["Gabriel", 2, 3], ["Feather Mural", 0, 3],
  ]],
  ["Smuggler", [
    ["Bless The Dead", 0, 3], ["Crackshot", 3, 3], ["Dead Lies", 0, 3], ["Give Nothing Back", 0, 3], ["Honor", 2, 3], ["Mutiny", 3, 3],
    ["Never Surrender", 0, 3], ["No Honor", 0, 3], ["Horrors Of The Deep", 2, 3], ["Tall Ship Conflict", 0, 3], ["See You In Hell", 0, 3],
    ["Sinner", 1, 3], ["Thief", 1, 3], ["Torn Wings", 0, 3], ["Mermaid's Curse", 2, 3], ["Jolly Roger", 0, 3], ["Skull Compass", 0, 3],
    ["Framed Tall Ship", 0, 3], ["Finders Keepers", 0, 3], ["Lost At Sea", 0, 3], ["Homeward Bound", 5, 3], ["Dead Tales", 0, 3],
    ["X Marks The Spot", 0, 3], ["Stylized Kraken", 3, 3], ["Pirate Captain", 0, 3], ["Claimed By The Beast", 0, 3],
  ]],
  ["Stunt", [
    ["Stunt Skull", 1, 3], ["8 Eyed Skull", 2, 3], ["Big Cat", 2, 3], ["Poison Wrench", 3, 3], ["Scorpion", 1, 3], ["Demon Spark Plug", 5, 3],
    ["Toxic Spider", 1, 3], ["Dagger Devil", 4, 3], ["Moonlight Ride", 2, 3], ["Arachnid of Death", 3, 3], ["Grave Vulture", 3, 3],
    ["Wheels of Death", 0, 3], ["Punk Biker", 0, 3], ["Dirt Track Hero", 4, 3], ["Bat Cat of Spades", 0, 3], ["Praying Gloves", 5, 3],
    ["Coffin Racer", 3, 3], ["Bat Wheel", 1, 3], ["Vintage Bully", 0, 3], ["Engine Heart", 0, 3], ["Piston Angel", 5, 3], ["Golden Cobra", 4, 3],
    ["Piston Head", 2, 3], ["Tanked", 2, 3], ["Road Kill", 0, 3], ["Speed Freak", 5, 3], ["Winged Wheel", 0, 3], ["Punk Road Hog", 0, 3],
    ["Quad Goblin", 4, 3], ["Majestic Finish", 0, 3], ["Man's Ruin", 0, 3], ["Stunt Jesus", 4, 3], ["Wheelie Mouse", 5, 3],
    ["Sugar Skull Trucker", 0, 3], ["Feather Road Kill", 0, 3], ["Stuntman's End", 2, 3], ["Biker Stallion", 3, 3], ["Big Grills", 0, 3],
    ["One Down Five Up", 3, 3], ["Kaboom", 2, 3], ["Monkey Chopper", 0, 3], ["Brapp", 0, 3], ["Flaming Quad", 1, 3], ["Engine Arm", 2, 3],
    ["Ram Skull", 0, 3], ["Severed Hand", 5, 3], ["Full Throttle", 0, 3], ["Brake Knife", 5, 3], ["Racing Doll", 0, 3], ["Seductive Mechanic", 3, 3],
  ]],
  ["Vinewood", [
    ["In the Pocket", 0, 3], ["Jackpot", 0, 3], ["Suits", 2, 3], ["Royal Flush", 0, 3], ["Lady Luck", 3, 3], ["Get Lucky", 2, 3],
    ["Wheel of Suits", 0, 3], ["777", 0, 3], ["Snake Eyes", 0, 3], ["Till Death Do Us Part", 0, 3], ["Photo Finish", 0, 3],
    ["Life's a Gamble", 0, 3], ["Skull of Suits", 0, 3], ["One-armed Bandit", 4, 3], ["Vice", 2, 3], ["The Jolly Joker", 0, 3],
    ["Rose & Aces", 0, 3], ["Roll the Dice", 0, 3], ["The Gambler's Life", 3, 3], ["Can't Win Them All", 2, 3], ["Cash is King", 5, 3],
    ["Show Your Hand", 0, 3], ["Blood Money", 0, 3], ["Lucky 7s", 0, 3], ["Cash Mouth", 0, 3], ["Queen of Roses", 3, 3], ["Banknote Rose", 2, 3],
    ["8-Ball Rose", 4, 3], ["Skull & Aces", 3, 3], ["The Table", 0, 3], ["The Royals", 0, 3], ["Gambling Royalty", 0, 3], ["Play Your Ace", 0, 3],
  ]],
  ["Classici", [
    ["Skull", 1, 3], ["Burning Heart", 2, 3], ["Grim Reaper Smoking Gun", 3, 3], ["Blackjack", 0, 3], ["Hustler", 0, 3], ["Angel", 0, 3],
    ["Skull and Sword", 5, 3], ["Racing Blonde", 2, 3], ["Los Santos Customs", 0, 3], ["Dragon and Dagger", 4, 3], ["Ride or Die", 3, 3],
    ["Blank Scroll", 0, 3], ["Embellished Scroll", 0, 3], ["Seven Deadly Sins", 0, 3], ["Trust No One", 0, 3], ["Racing Brunette", 2, 3],
    ["Clown", 0, 3], ["Clown and Gun", 0, 3], ["Clown Dual Wield", 0, 3], ["Clown Dual Wield Dollars", 0, 3], ["Brotherhood", 3, 3],
    ["Dragons", 3, 3], ["Melting Skull", 4, 3], ["Dragons and Skull", 3, 3], ["Faith", 0, 3], ["Serpents", 2, 3], ["Oriental Mural", 2, 3],
    ["The Warrior", 5, 3], ["Dragon Mural", 4, 3], ["Skull on the Cross", 0, 3], ["LS Flames", 0, 3], ["LS Script", 0, 3],
    ["Los Santos Bills", 0, 3], ["Eagle and Serpent", 0, 3], ["Flower Mural", 3, 3], ["Zodiac Skull", 2, 3], ["Evil Clown", 0, 3], ["Tribal", 5, 3],
    ["Serpent Skull", 3, 3], ["The Wages of Sin", 0, 3], ["Dragon", 0, 3], ["Serpent Skull", 4, 3], ["Fiery Dragon", 5, 3], ["Hottie", 4, 3],
    ["Flaming Cross", 0, 3], ["LS Bold", 0, 3], ["Smoking Dagger", 4, 3], ["Virgin Mary", 3, 3], ["Mermaid", 3, 3], ["Trinity Knot", 0, 3],
    ["Lucky Celtic Dogs", 0, 3], ["Lady M", 2, 3], ["Faith", 4, 3], ["Chinese Dragon", 4, 3], ["Flaming Shamrock", 0, 3], ["Dragon", 4, 3],
    ["Way of the Gun", 0, 3], ["Grim Reaper", 4, 3], ["Dagger", 3, 3], ["Broken Skull", 5, 3], ["Flaming Skull", 5, 3], ["Dope Skull", 2, 3],
    ["Flaming Scorpion", 5, 3], ["Indian Ram", 5, 3], ["Stone Cross", 0, 3], ["Skulls and Rose", 0, 3], ["Lion", 3, 3],
  ]],
];

export const MAX_TATTOOS = 64;
export const TATTOO_ZONES = [tr('Busto'), tr('Testa'), tr('Braccio sinistro'), tr('Braccio destro'), tr('Gamba sinistra'), tr('Gamba destra')];
/** Inquadratura giusta per ogni zona. */
export const ZONE_CAMERA = ['chest', 'face', 'chest', 'chest', 'legs', 'legs'];
export const TATTOO_SETS = DATA.map(([label]) => label);

export interface Tattoo { id: number; name: string; set: number; zone: number; bodies: number }
export const TATTOOS: Tattoo[] = DATA.flatMap(([, items], set) => items.map(([name, zone, bodies]) => ({ id: 0, name, set, zone, bodies }))).map((t, id) => ({ ...t, id }));
