using static CitizenFX.Core.Native.API;

namespace Nexo
{
    internal static partial class L
    {
        /// <summary>Una sola impostazione per tutto NEXO: setr ench_lang "it" oppure "en" in server.cfg.</summary>
        static partial void Detect(ref string lang) => lang = GetConvar("ench_lang", "it");
    }
}
