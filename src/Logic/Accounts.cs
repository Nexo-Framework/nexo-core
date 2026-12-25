using System;
using System.Globalization;

namespace Nexo
{
    /// <summary>
    /// Conti e tipi di denaro del framework: contanti, banca e conti società ("society:lavoro").
    /// Niente conto "nero" separato per ora: se servirà, sarà una decisione di M8 (docs/DECISIONS.md D17).
    /// </summary>
    internal static class Accounts
    {
        public const string Cash = "cash", Bank = "bank", SocietyPrefix = "society:";
        public const long Max = 1000000000;

        public static bool IsPlayer(string account) => account == Cash || account == Bank;

        public static bool IsSociety(string account)
            => account != null && account.StartsWith(SocietyPrefix, StringComparison.Ordinal)
               && JobBook.ValidId(account.Substring(SocietyPrefix.Length));

        public static bool Valid(string account) => IsPlayer(account) || IsSociety(account);

        public static string Society(string job) => SocietyPrefix + job;

        /// <summary>Id del lavoro di un conto società, oppure null.</summary>
        public static string JobOf(string account) => IsSociety(account) ? account.Substring(SocietyPrefix.Length) : null;

        public static string Pack(long balance) => "1|" + balance.ToString(CultureInfo.InvariantCulture);

        /// <summary>Formato KVP delle società: 1|saldo. Restituisce false se il testo non è valido.</summary>
        public static bool Unpack(string text, out long balance)
        {
            balance = 0;
            var p = (text ?? "").Split('|');
            if (p.Length < 2 || p[0] != "1" || !long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out balance)) return false;
            if (balance < 0 || balance > Max) { balance = 0; return false; }
            return true;
        }
    }
}
