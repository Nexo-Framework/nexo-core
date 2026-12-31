using System.Collections.Generic;

namespace Nexo
{
    /// <summary>Oggetto di GTA che rappresenta un pezzo in mano o a terra. I nomi vengono dall'inventario RP di ENCH 2; se il gioco non ne conosce uno si usa il sacchetto.</summary>
    internal static class ItemProps
    {
        public static readonly string[] Fallback = { "prop_paper_bag_small", "hei_prop_hei_paper_bag", "prop_cs_heist_bag_02" };

        private static readonly Dictionary<string, string> Models = new Dictionary<string, string>
        {
            { "water", "prop_ld_flow_bottle" }, { "bread", "prop_cs_burger_01" }, { "snack", "prop_food_bs_chips" }, { "coffee", "p_amb_coffeecup_01" }, { "soda", "prop_ecola_can" }, { "energy_drink", "prop_energy_drink" },
            { "medkit", "prop_ld_health_pack" }, { "bandage", "prop_rolled_sock_02" }, { "painkiller", "prop_cs_pills" }, { "phone", "prop_npc_phone_02" }, { "radio", "prop_cs_hand_radio" }, { "flashlight", "prop_cs_police_torch" },
            { "lockpick", "prop_tool_screwdvr01" }, { "screwdriver", "prop_tool_screwdvr01" }, { "duct_tape", "prop_gaffer_tape" }, { "rope", "prop_rope_hook_01" }, { "repairkit", "prop_tool_box_04" },
            { "money_case", "prop_ld_case_01" }, { "gold_bar", "prop_gold_bar" }, { "diamond", "h4_prop_h4_diamond_01a" }, { "id_card", "p_ld_id_card_01" }, { "documents", "prop_cs_documents_01" }, { "handcuffs", "p_cs_cuffs_02_s" }, { "wallet", "prop_ld_wallet_01" },
            { "backpack", "prop_michael_backpack" }, { "canapa", "prop_drug_package_02" }, { "bustina", "prop_meth_bag_01" },
            { "cookie_classic", "prop_amb_donut" }, { "cookie_choco", "prop_amb_donut" }, { "cookie_butter", "prop_amb_donut" }, { "cookie_burnt", "prop_amb_donut" },
            { "flour", "bkr_prop_coke_powderedmilk" }, { "sugar", "prop_food_sugarjar" }, { "butter", "prop_cs_package_01" }, { "eggs", "prop_food_bag1" }, { "choc_chips", "prop_choc_ego" },
            { "dough_classic", "prop_cs_bowl_01b" }, { "dough_choco", "prop_cs_bowl_01b" }, { "dough_butter", "prop_cs_bowl_01b" },
            { "knife", "w_me_knife_01" }, { "bat", "w_me_bat" }, { "pistol", "w_pi_pistol" }, { "smg", "w_sb_smg" }, { "shotgun", "w_sg_pumpshotgun" },
            { "ammo", "prop_ld_ammo_pack_01" }, { "ammo_smg", "prop_ld_ammo_pack_02" }, { "ammo_shotgun", "prop_ld_ammo_pack_03" },
            { "nexo_lager", "boisson_patoche" }, { "nexo_classic", "boisson_duff" }, { "nexo_ipa", "boisson_dvr" }, { "nexo_sunrise", "boisson_dbz" }, { "nexo_power", "boisson_hulk" }, { "nexo_ice", "boisson_marvel" },
            { "nexo_milk", "boisson_milk" }, { "nexo_energy", "boisson_onepunch" }, { "nexo_juice", "boisson_yoshi" },
        };

        public static IEnumerable<string> Names => Models.Keys;
        public static string Of(string item) => item != null && Models.TryGetValue(item, out string m) ? m : Fallback[0];
    }
}
